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
        private readonly IConnectomeDecoder _decoder;
        private readonly Dictionary<string, UniTask<Connectome>> _loads = new Dictionary<string, UniTask<Connectome>>();

        public ConnectomeLibrary(IConnectomeDecoder decoder) => _decoder = decoder;

        public UniTask<Connectome> LoadAsync(string file, IProgress<float> progress, CancellationToken cancellationToken)
        {
            if (_loads.TryGetValue(file, out var pending)) return pending;
            var load = DownloadAsync(file, progress, cancellationToken).Preserve();
            _loads[file] = load;
            return load;
        }

        private async UniTask<Connectome> DownloadAsync(string file, IProgress<float> progress, CancellationToken cancellationToken)
        {
            var url = Path.Combine(Application.streamingAssetsPath, "Connectomes", file + ".cnx").Replace('\\', '/');
            if (!url.Contains("://")) url = "file://" + url;
            try
            {
                using var request = UnityWebRequest.Get(url);
                await request.SendWebRequest().ToUniTask(progress, cancellationToken: cancellationToken);
                if (request.result != UnityWebRequest.Result.Success) throw new IOException($"Could not load connectome '{file}': {request.error}");
                var connectome = _decoder.Decode(request.downloadHandler.data);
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
