using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace RainPost
{
    public interface ISaveRepository
    {
        bool Read(out string json, out string id, out int revision);
        void Save(string id, int revision, string json, bool newGame = false);
        void Recover(string id, int revision, string json);
        void Finish(string id, string json, int revision);
        List<string> ListHistory(int limit);
    }

    public sealed class DataManager
    {
        readonly ISaveRepository store;
        public DataManager(ISaveRepository store) => this.store = store;

        public Run Load()
        {
            if (!store.Read(out var json, out var id, out var revision)) return null;
            var saved = JsonUtility.FromJson<Run>(json);
            if (saved == null) throw new InvalidDataException("无法读取当前进度。");
            if(saved.version==3)saved.trip=null;
            saved.Validate(id, revision);
            return saved;
        }

        public IEnumerable<Run> History()
        {
            foreach (var json in store.ListHistory(100))
            {
                var r = JsonUtility.FromJson<Run>(json);
                if(r?.version==3)r.trip=null;
                if (r != null && r.step >= 0 && r.step < (r.version==4?Journey.Floors:6)) yield return r;
            }
        }

        public void Start(Run run, bool recover)
        {
            var json = JsonUtility.ToJson(run);
            if (recover) store.Recover(run.id, 0, json);
            else store.Save(run.id, 0, json, true);
        }

        public void Save(Run run)
        {
            run.Validate(run.id, run.revision);
            store.Save(run.id, run.revision, JsonUtility.ToJson(run));
        }

        public void Finish(Run run) => store.Finish(run.id, JsonUtility.ToJson(run), run.revision);
    }
}
