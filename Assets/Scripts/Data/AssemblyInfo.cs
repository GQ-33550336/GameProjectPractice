using System.Runtime.CompilerServices;

// Only the business assembly writes transient data. No runtime reference to it.
[assembly: InternalsVisibleTo("RainPost.Business")]
