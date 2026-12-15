using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using SynapseWorld.Neuro.Logic;
using UnityEngine;
using UnityEngine.Networking;

namespace SynapseWorld.Neuro
{
    internal sealed class ConnectomeLibrary : IConnectomeLibrary
    {
        private readonly IConnectomeFactory _factory;
        private readonly Dictionary<string, UniTask<IConnectome>> _loads = new Dictionary<string, UniTask<IConnectome>>();

        public ConnectomeLibrary(IConnectomeFactory factory) => _factory = factory;

        public UniTask<IConnectome> LoadAsync(string file, IProgress<float> progress, CancellationToken cancellationToken)
        {
            if (_loads.TryGetValue(file, out var pending)) return pending;
            var load = DownloadAsync(file, progress, cancellationToken).Preserve();
            _loads[file] = load;
            return load;
        }

        private async UniTask<IConnectome> DownloadAsync(string file, IProgress<float> progress, CancellationToken cancellationToken)
        {
            var url = Path.Combine(Application.streamingAssetsPath, "Connectomes", file + ".cnx").Replace('\\', '/');
            if (!url.Contains("://")) url = "file://" + url;
            try
            {
                using var request = UnityWebRequest.Get(url);
                await request.SendWebRequest().ToUniTask(progress, cancellationToken: cancellationToken);
                if (request.result != UnityWebRequest.Result.Success) throw new IOException($"Could not load connectome '{file}': {request.error}");
                var connectome = _factory.Create(request.downloadHandler.data);
                progress?.Report(1f);
                return connectome;
            }
            catch
            {
                _loads.Remove(file);
                throw;
            }
        }
    }
}
