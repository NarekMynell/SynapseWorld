using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using SynapseWorld.Neuro.Logic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace SynapseWorld.Neuro
{
    internal sealed class ConnectomeLibrary : IConnectomeLibrary
    {
        // A file is read this long in a frame, in steps of so many connections.
        private const double SecondsAtOnce = 0.006;
        private const int ConnectionsAtOnce = 100000;

        // Pieces of a file that are on their way while one is read: the line is never idle, and memory holds three at most.
        private const int Ahead = 2;

        private readonly IConnectomeFactory _factory;
        // A completion source, because several animals may wait for the same file at once.
        private readonly Dictionary<string, UniTaskCompletionSource<IConnectome>> _loads = new Dictionary<string, UniTaskCompletionSource<IConnectome>>();

        public ConnectomeLibrary(IConnectomeFactory factory) => _factory = factory;

        public UniTask<IConnectome> LoadAsync(string file, CancellationToken cancellationToken)
        {
            if (_loads.TryGetValue(file, out var pending)) return pending.Task;
            var load = new UniTaskCompletionSource<IConnectome>();
            _loads[file] = load;
            FillAsync(load, file, cancellationToken).Forget();
            return load.Task;
        }

        // A load that fails is forgotten, so that the next animal tries again.
        private async UniTaskVoid FillAsync(UniTaskCompletionSource<IConnectome> load, string file, CancellationToken cancellationToken)
        {
            try
            {
                load.TrySetResult(await DownloadAsync(file, cancellationToken));
            }
            catch (OperationCanceledException canceled)
            {
                _loads.Remove(file);
                load.TrySetCanceled(canceled.CancellationToken);
            }
            catch (Exception failure)
            {
                _loads.Remove(file);
                load.TrySetException(failure);
            }
        }

        private async UniTask<IConnectome> DownloadAsync(string file, CancellationToken cancellationToken)
        {
            var reading = _factory.Begin();
            var pieces = new List<UnityWebRequestAsyncOperation>();
            try
            {
                while (true)
                {
                    AskAhead(pieces, file, reading);
                    var piece = reading.Piece;
                    using var request = await ArriveAsync(pieces[piece], file, cancellationToken);
                    // Read where it was downloaded to, without a copy: the memory of a browser's page grows for it and never shrinks.
                    var data = request.downloadHandler.nativeData;
                    while (reading.Piece == piece)
                    {
                        var connectome = ReadOn(reading, data);
                        if (connectome != null) return connectome;
                        AskAhead(pieces, file, reading);
                        await UniTask.Yield(cancellationToken);
                    }
                }
            }
            finally
            {
                foreach (var piece in pieces) piece.webRequest.Dispose();
            }
        }

        // How many pieces there are is known once the head of the first is read.
        private static void AskAhead(List<UnityWebRequestAsyncOperation> pieces, string file, IConnectomeReading reading)
        {
            var wanted = Math.Min(Math.Max(reading.Pieces, 1), reading.Piece + 1 + Ahead);
            while (pieces.Count < wanted) pieces.Add(Ask(pieces.Count == 0 ? file : $"{file}.{pieces.Count}"));
        }

        private static UnityWebRequestAsyncOperation Ask(string name)
        {
            var url = Path.Combine(Application.streamingAssetsPath, "Connectomes", name + ".cnx").Replace('\\', '/');
            if (!url.Contains("://")) url = "file://" + url;
            var request = UnityWebRequest.Get(url);
            // A browser that keeps the file is to ask whether it is still the same: no animal runs on an older wiring.
            request.SetRequestHeader("Cache-Control", "max-age=0");
            return request.SendWebRequest();
        }

        private static async UniTask<UnityWebRequest> ArriveAsync(UnityWebRequestAsyncOperation piece, string file, CancellationToken cancellationToken)
        {
            try
            {
                return await piece.ToUniTask(cancellationToken: cancellationToken);
            }
            catch (UnityWebRequestException failure)
            {
                throw new IOException($"Could not load connectome '{file}': {failure.Error}", failure);
            }
        }

        private static IConnectome ReadOn(IConnectomeReading reading, NativeArray<byte>.ReadOnly data)
        {
            var enough = Time.realtimeSinceStartupAsDouble + SecondsAtOnce;
            var piece = reading.Piece;
            IConnectome connectome;
            do connectome = reading.Advance(data.AsReadOnlySpan(), ConnectionsAtOnce);
            while (connectome == null && reading.Piece == piece && Time.realtimeSinceStartupAsDouble < enough);
            return connectome;
        }
    }
}
