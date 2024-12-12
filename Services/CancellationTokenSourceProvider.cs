using System;
using System.Collections.Generic;
using System.Threading;

namespace GsHoangAnh.Api.Services
{
    public class CancellationTokenSourceProvider
    {
        private Dictionary<Guid, CancellationTokenSource> sources;
        private Dictionary<string, Guid> sourceNames;
        public CancellationTokenSourceProvider()
        {
            sources = new Dictionary<Guid, CancellationTokenSource>();
            sourceNames = new Dictionary<string, Guid>();
        }

        public CancellationTokenSource CreateCancellationTokenSource(out Guid id, string sourceName = null)
        {
            id = Guid.NewGuid();
            var source = new CancellationTokenSource();
            sources.Add(id, source);

            if (!string.IsNullOrWhiteSpace(sourceName))
            {
                sourceNames[sourceName] = id;
            }

            return source;
        }

        public CancellationTokenSource GetCancellationTokenSource(Guid id)
        {
            if (sources.ContainsKey(id))
            {
                return sources[id];
            }
            return null;
        }

        public bool IsSourceCreated(string sourceName)
        {
            if (sourceNames.ContainsKey(sourceName))
            {
                var id = sourceNames[sourceName];
                return GetCancellationTokenSource(id) != null;
            }
            return false;
        }

        public void ClearSource(string sourceName)
        {
            if (sourceNames.ContainsKey(sourceName))
            {
                var id = sourceNames[sourceName];
                RemoveCancelTokenSource(id);
                sourceNames.Remove(sourceName);
            }
        }

        public void RemoveCancelTokenSource(Guid id)
        {
            if (sources.ContainsKey(id))
            {
                sources.Remove(id);
            }
        }
    }
}