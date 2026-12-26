using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

internal enum TransferState { Running, Retrying, Completed, Skipped, Failed }

internal sealed class TransferQueue
{
    public int Completed { get; private set; }
    public int Skipped { get; private set; }
    public int Failed { get; private set; }

    public async Task Run(IEnumerable<string> paths, Func<string, Task<bool>> transfer,
        Func<Task<bool>> reconnect, Action<string, TransferState, string> report, CancellationToken token)
    {
        foreach (var path in paths)
        {
            for (int attempt = 0; ; attempt++)
            {
                token.ThrowIfCancellationRequested();
                report(path, attempt == 0 ? TransferState.Running : TransferState.Retrying, null);
                Exception error = null;
                bool saved = false;
                try { saved = await transfer(path); }
                catch (OperationCanceledException) { throw; }
                catch (Exception e) { error = e; }

                if (error == null)
                {
                    if (saved) Completed++;
                    else Skipped++;
                    report(path, saved ? TransferState.Completed : TransferState.Skipped, null);
                    break;
                }

                token.ThrowIfCancellationRequested();
                if (attempt == 0 && await reconnect()) continue;
                Failed++;
                report(path, TransferState.Failed, error.Message);
                break;
            }
        }
        token.ThrowIfCancellationRequested();
    }
}
