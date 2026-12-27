using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace RainPost
{
    /// <summary>
    /// One active run and a permanent results ledger. The game owns its JSON schema.
    /// Every call closes its connection, including on errors and editor reloads.
    /// </summary>
    public sealed class PostStore : ISaveRepository
    {
        readonly string path;
        static readonly object Gate = new object();
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        const int MaxPayloadBytes = 2 * 1024 * 1024;

        public PostStore(string dbPath)
        {
            path = Path.GetFullPath(dbPath);
        }

        public bool HasSave { get { string ignored; return Read(out ignored); } }

        public bool Read(out string json)
        {
            string id;
            int revision;
            return Read(out json, out id, out revision);
        }

        public bool Read(out string json, out string runId, out int revision)
        {
            lock (Gate)
            using (var db = new Database(path))
                return ReadActive(db, out json, out runId, out revision);
        }

        static bool ReadActive(Database db, out string json, out string runId, out int revision)
        {
            using (var row = db.Query("SELECT run_id, revision, payload, digest FROM active WHERE slot=1"))
            {
                if (!row.Next())
                {
                    json = runId = null;
                    revision = -1;
                    return false;
                }
                runId = row.Text(0);
                revision = row.Int(1);
                json = row.Text(2);
                if (revision < 0 || row.Text(3) != Digest(runId, revision, json)) throw Damaged();
                return true;
            }
        }

        /// <summary>
        /// Pass the NEW revision. Every normal save must advance exactly one revision.
        /// Use newGame only when starting a new run with a new ID, after any confirmation.
        /// An identical retry after a successful commit is safe.
        /// </summary>
        public void Save(string runId, int newRevision, string json, bool newGame = false)
        {
            Validate(runId, newRevision, json);
            lock (Gate)
            using (var db = new Database(path))
            {
                db.Write(() =>
                {
                    string oldJson, oldId;
                    int oldRevision;
                    bool exists = ReadActive(db, out oldJson, out oldId, out oldRevision);
                    if (exists && runId == oldId && newRevision == oldRevision && oldJson == json) return;
                    if (newGame)
                    {
                        if (runId == oldId || Finished(db, runId)) throw Conflict();
                        Start(db, runId, newRevision, json);
                        return;
                    }

                    if (!exists || oldId != runId || newRevision - 1 != oldRevision) throw Conflict();
                    db.Exec("UPDATE active SET revision=?,payload=?,digest=? " +
                            "WHERE slot=1 AND run_id=? AND revision=?",
                        newRevision, json, Digest(runId, newRevision, json), runId, oldRevision);
                    if (db.Changes != 1) throw Conflict();
                });
            }
        }

        static void Start(Database db, string runId, int revision, string json)
        {
            db.Exec("INSERT OR REPLACE INTO active(slot,run_id,revision,payload,digest) VALUES(1,?,?,?,?)",
                runId, revision, json, Digest(runId, revision, json));
        }

        static bool Finished(Database db, string runId)
        {
            using (var row = db.Query("SELECT 1 FROM history WHERE run_id=?", runId))
                return row.Next();
        }

        /// <summary>A repeated finish never consumes a different, newer run.</summary>
        public void Finish(string runId, string historyJson, int expectedRevision = -1, bool pending = false, bool storyClear = false, CollectionData rewards = null)
        {
            Validate(runId, 0, historyJson);
            lock (Gate)
            using (var db = new Database(path))
            {
                db.Write(() =>
                {
                    if (Finished(db, runId)) return;
                    string json, id;
                    int revision = expectedRevision;
                    if (!pending && (!ReadActive(db, out json, out id, out revision) || id != runId ||
                        (expectedRevision >= 0 && expectedRevision != revision))) throw Conflict();

                    db.Exec("INSERT INTO history(run_id,payload,digest) VALUES(?,?,?)",
                        runId, historyJson, Digest(runId, -1, historyJson));
                    // A new run has no claim on the previous checkpoint until explicitly saved.
                    if (!pending)
                    {
                        db.Exec("DELETE FROM active WHERE slot=1 AND run_id=? AND revision=?", runId, revision);
                        if (db.Changes != 1) throw Conflict();
                    }
                    if (rewards!=null) WriteCollection(db,rewards);
                    if (storyClear) UnlockStory(db);
                });
            }
        }

        public CollectionData ReadCollection()
        {
            lock(Gate)
            using(var db=new Database(path))
            {
                using(var table=db.Query("SELECT 1 FROM sqlite_master WHERE type='table' AND name='collection'"))
                    if(!table.Next())return new CollectionData();
                using(var row=db.Query("SELECT revision,payload,digest FROM collection WHERE slot=1")){
                    if(!row.Next())return new CollectionData();
                    string json=row.Text(1);
                    if(row.Text(2)!=Digest("collection",row.Int(0),json))throw Damaged();
                    var value=UnityEngine.JsonUtility.FromJson<CollectionData>(json);
                    if(value==null||value.revision!=row.Int(0)||value.levels?.Length!=3)throw Damaged();
                    return value;
                }
            }
        }

        public void SaveCollection(CollectionData value)
        {
            lock(Gate)
            using(var db=new Database(path))db.Write(()=>WriteCollection(db,value));
        }

        static void WriteCollection(Database db,CollectionData value)
        {
            db.Exec("CREATE TABLE IF NOT EXISTS collection(slot INTEGER PRIMARY KEY CHECK(slot=1),revision INTEGER,payload TEXT,digest TEXT)");
            string json=UnityEngine.JsonUtility.ToJson(value);
            using(var row=db.Query("SELECT revision,payload FROM collection WHERE slot=1")){
                bool exists=row.Next();
                int revision=exists?row.Int(0):0;
                if(exists&&revision==value.revision&&row.Text(1)==json)return;
                if(revision+1!=value.revision)throw Conflict();
            }
            db.Exec("INSERT OR REPLACE INTO collection VALUES(1,?,?,?)",value.revision,json,Digest("collection",value.revision,json));
        }

        static void UnlockStory(Database db)
        {
            db.Exec("CREATE TABLE IF NOT EXISTS milestones(name TEXT PRIMARY KEY)");
            db.Exec("INSERT OR IGNORE INTO milestones(name) VALUES('story')");
        }

        // Older clients recorded the final signature only in the results ledger.
        static bool HasLegacyVictory(Database db)
        {
            using (var rows=db.Query("SELECT run_id,payload,digest FROM history ORDER BY seq DESC"))
            {
                while(rows.Next())
                {
                    string id=rows.Text(0),json=rows.Text(1);
                    if(rows.Text(2)!=Digest(id,-1,json))continue;
                    Run r;
                    try{r=UnityEngine.JsonUtility.FromJson<Run>(json);}
                    catch(ArgumentException){continue;}
                    if(r!=null && r.id==id && r.version==3 && r.StoryClear)return true;
                }
            }
            return false;
        }

        public bool StoryCleared()
        {
            lock (Gate)
            using (var db = new Database(path))
            {
                using (var table = db.Query("SELECT 1 FROM sqlite_master WHERE type='table' AND name='milestones'"))
                    if (table.Next())
                        using (var row = db.Query("SELECT 1 FROM milestones WHERE name='story'"))
                            if(row.Next())return true;
                if(!HasLegacyVictory(db))return false;
                db.Write(()=>UnlockStory(db));
                return true;
            }
        }

        public List<string> ListHistory(int limit = 50)
        {
            var results = new List<string>();
            lock (Gate)
            using (var db = new Database(path))
            using (var rows = db.Query("SELECT run_id,payload,digest FROM history ORDER BY seq DESC LIMIT ?", Math.Max(0, limit)))
            {
                while (rows.Next())
                {
                    string json = rows.Text(1);
                    if (rows.Text(2) != Digest(rows.Text(0), -1, json))
                        throw new InvalidDataException("历史记录损坏，原始文件已保留。");
                    results.Add(json);
                }
            }
            return results;
        }

        /// <summary>
        /// Call only after the user confirms starting over with a damaged or incompatible save.
        /// Keep the whole old file and, when the tables still work, keep history in the new game.
        /// Storage/permission/lock errors do not trigger replacement.
        /// </summary>
        public void Recover(string runId, int revision, string json)
        {
            Validate(runId, revision, json);
            lock (Gate)
            {
                if (!File.Exists(path))
                {
                    Save(runId, revision, json, true);
                    return;
                }
                string suffix = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)
                    + "-" + Guid.NewGuid().ToString("N").Substring(0, 8);
                string backup = path + "." + suffix + ".bak";
                try
                {
                    using (var db = new Database(path))
                    {
                        db.Write(() =>
                        {
                            if (Finished(db, runId)) throw Conflict();
                            // Before the first write the main file contains the previous committed state.
                            File.Copy(path, backup);
                            if (File.Exists(path + "-wal")) File.Copy(path + "-wal", backup + "-wal");
                            Start(db, runId, revision, json);
                        });
                    }
                }
                catch (InvalidDataException)
                {
                    // Never apply old journal records to a newly created database.
                    foreach (string ext in new[] { "-wal", "-shm", "-journal" })
                        if (File.Exists(path + ext))
                            throw new IOException("旧存档仍有待恢复的日志，请关闭其他游戏窗口后重试。");
                    string staging = path + "." + suffix + ".new";
                    new PostStore(staging).Save(runId, revision, json, true);
                    File.Replace(staging, path, File.Exists(backup) ? backup + ".original" : backup);
                }
            }
        }

        static void Validate(string id, int revision, string json)
        {
            if (string.IsNullOrWhiteSpace(id) || id.Length > 256 || id.IndexOf('\0') >= 0 || revision < 0 ||
                string.IsNullOrWhiteSpace(json) || json.IndexOf('\0') >= 0 || Utf8.GetByteCount(json) > MaxPayloadBytes)
                throw new ArgumentException("存档参数无效，无法保存。");
        }

        // Detect accidental payload or metadata damage before passing it to the game.
        static string Digest(string id, int revision, string json)
        {
            using (var hash = SHA256.Create())
            {
                string value = id + "\0" + revision.ToString(CultureInfo.InvariantCulture) + "\0" + json;
                return Convert.ToBase64String(hash.ComputeHash(Utf8.GetBytes(value)));
            }
        }

        static InvalidDataException Damaged()
        {
            return new InvalidDataException("存档损坏或版本不兼容，原始文件已保留。");
        }

        static InvalidOperationException Conflict()
        {
            return new InvalidOperationException("本局进度已经改变，请返回菜单重新读取。");
        }

        // System SQLite keeps the Windows build self-contained. Use UTF-8 byte buffers
        // rather than platform ANSI strings for player names, paths and payloads.
        sealed class Database : IDisposable
        {
#if UNITY_EDITOR_OSX || UNITY_EDITOR_LINUX || (!UNITY_EDITOR && (UNITY_STANDALONE_OSX || UNITY_STANDALONE_LINUX))
            const string Library = "sqlite3";
            const CallingConvention Abi = CallingConvention.Cdecl;
#else
            const string Library = "winsqlite3.dll";
            const CallingConvention Abi = CallingConvention.StdCall;
#endif
            [DllImport(Library, CallingConvention=Abi)] static extern int sqlite3_open_v2(byte[] name, out IntPtr connection, int flags, IntPtr vfs);
            [DllImport(Library, CallingConvention=Abi)] static extern int sqlite3_close(IntPtr connection);
            [DllImport(Library, CallingConvention=Abi)] static extern int sqlite3_busy_timeout(IntPtr connection, int milliseconds);
            [DllImport(Library, CallingConvention=Abi)] static extern int sqlite3_changes(IntPtr connection);
            [DllImport(Library, CallingConvention=Abi)] static extern int sqlite3_prepare_v2(IntPtr connection, byte[] sql, int size, out IntPtr statement, IntPtr tail);
            [DllImport(Library, CallingConvention=Abi)] static extern int sqlite3_step(IntPtr statement);
            [DllImport(Library, CallingConvention=Abi)] static extern int sqlite3_finalize(IntPtr statement);
            [DllImport(Library, CallingConvention=Abi)] static extern int sqlite3_bind_text(IntPtr statement, int index, byte[] text, int count, IntPtr lifetime);
            [DllImport(Library, CallingConvention=Abi)] static extern int sqlite3_bind_int(IntPtr statement, int index, int value);
            [DllImport(Library, CallingConvention=Abi)] static extern int sqlite3_column_int(IntPtr statement, int index);
            [DllImport(Library, CallingConvention=Abi)] static extern IntPtr sqlite3_column_text(IntPtr statement, int index);
            [DllImport(Library, CallingConvention=Abi)] static extern int sqlite3_column_bytes(IntPtr statement, int index);

            IntPtr handle;
            public int Changes { get { return sqlite3_changes(handle); } }

            public Database(string file)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                // SQLite would otherwise silently reinitialize a file truncated to zero bytes.
                if (File.Exists(file) && new FileInfo(file).Length == 0) throw Damaged();
                try
                {
                    const int readWriteCreate = 2 | 4;
                    Check(sqlite3_open_v2(Utf8.GetBytes(file + "\0"), out handle, readWriteCreate, IntPtr.Zero));
                    Check(sqlite3_busy_timeout(handle, 1200));
                    Exec("PRAGMA synchronous=FULL");
                    int version = Version();
                    if (version == 0)
                    {
                        Write(() =>
                        {
                            int current = Version();
                            if (current == 1) return;
                            if (current != 0) throw Damaged();
                            using (var row = Query("SELECT 1 FROM sqlite_master LIMIT 1"))
                                if (row.Next()) throw Damaged();
                            Exec("CREATE TABLE active(slot INTEGER PRIMARY KEY CHECK(slot=1)," +
                                 "run_id TEXT NOT NULL,revision INTEGER NOT NULL CHECK(revision>=0)," +
                                 "payload TEXT NOT NULL,digest TEXT NOT NULL)");
                            Exec("CREATE TABLE history(seq INTEGER PRIMARY KEY,run_id TEXT UNIQUE NOT NULL," +
                                 "payload TEXT NOT NULL,digest TEXT NOT NULL)");
                            Exec("PRAGMA user_version=1");
                        });
                    }
                    else if (version != 1) throw Damaged();
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }

            int Version()
            {
                using (var row = Query("PRAGMA user_version"))
                {
                    if (!row.Next()) throw Damaged();
                    return row.Int(0);
                }
            }

            public void Write(Action work)
            {
                Exec("BEGIN IMMEDIATE");
                try
                {
                    work();
                    Exec("COMMIT");
                }
                catch
                {
                    // Closing the last handle also rolls back an uncommitted transaction.
                    try { Exec("ROLLBACK"); }
                    catch (IOException) { }
                    catch (InvalidDataException) { } // SQLite may already have rolled back.
                    throw;
                }
            }

            public Rows Query(string sql, params object[] parameters)
            {
                return new Rows(handle, sql, parameters);
            }

            public void Exec(string sql, params object[] parameters)
            {
                using (var rows = Query(sql, parameters)) { while (rows.Next()) { } }
            }

            public void Dispose()
            {
                if (handle == IntPtr.Zero) return;
                sqlite3_close(handle);
                handle = IntPtr.Zero;
            }

            static void Check(int result)
            {
                switch (result & 255)
                {
                    case 0: return;
                    case 1: case 11: case 17: case 24: case 26: throw Damaged();
                    case 5: case 6: throw new IOException("存档正被占用，请稍后重试。");
                    case 8: case 14: throw new IOException("无法写入存档目录，请检查文件权限。");
                    case 13: throw new IOException("剩余空间不足，无法保存游戏。");
                    default: throw new IOException("读写存档失败，请重试。SQLite " + result);
                }
            }

            public sealed class Rows : IDisposable
            {
                IntPtr statement;
                public Rows(IntPtr handle, string sql, object[] args)
                {
                    try
                    {
                        Check(sqlite3_prepare_v2(handle, Utf8.GetBytes(sql + "\0"), -1, out statement, IntPtr.Zero));
                        for (int i = 0; i < args.Length; i++)
                        {
                            if (args[i] is int)
                                Check(sqlite3_bind_int(statement, i + 1, (int)args[i]));
                            else
                            {
                                byte[] value = Utf8.GetBytes((string)args[i]);
                                // SQLITE_TRANSIENT makes SQLite copy the bytes before returning.
                                Check(sqlite3_bind_text(statement, i + 1, value, value.Length, new IntPtr(-1)));
                            }
                        }
                    }
                    catch { Dispose(); throw; }
                }
                public bool Next()
                {
                    int result = sqlite3_step(statement);
                    if (result == 100) return true;  // SQLITE_ROW
                    if (result != 101) Check(result); // SQLITE_DONE
                    return false;
                }
                public int Int(int index) { return sqlite3_column_int(statement, index); }
                public string Text(int index)
                {
                    IntPtr src = sqlite3_column_text(statement, index);
                    int count = sqlite3_column_bytes(statement, index);
                    if (src == IntPtr.Zero || count < 1 || count > MaxPayloadBytes) throw Damaged();
                    byte[] bytes = new byte[count];
                    Marshal.Copy(src, bytes, 0, count);
                    try { return Utf8.GetString(bytes); }
                    catch (DecoderFallbackException) { throw Damaged(); }
                }
                public void Dispose()
                {
                    if (statement == IntPtr.Zero) return;
                    sqlite3_finalize(statement);
                    statement = IntPtr.Zero;
                }
            }
        }
    }
}
