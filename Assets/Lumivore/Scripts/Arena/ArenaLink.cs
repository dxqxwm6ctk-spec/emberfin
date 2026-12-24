using System;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;

namespace Lumivore
{
    /// <summary>One line to the server. It lives on background threads; the game empties Inbox once a frame. A line that ends is thrown away and a new one made.</summary>
    public sealed class ArenaLink
    {
        public readonly ConcurrentQueue<byte[]> Inbox = new(); public volatile bool Open, Ended; public volatile int Code; /* why the server closed it; 0 when the line just dropped */ public volatile string Why;
        readonly ClientWebSocket ws = new(); readonly CancellationTokenSource stop = new(); readonly ConcurrentQueue<byte[]> outbox = new(); readonly SemaphoreSlim more = new(0); const int Patience = 30000; volatile bool leaving;
        public ArenaLink(string url, params byte[][] hello) { ws.Options.KeepAliveInterval = TimeSpan.FromSeconds(15); foreach (var m in hello) Send(m); Task.Run(() => Run(new Uri(url))); }
        public void Send(byte[] m) { if (Ended) return; outbox.Enqueue(m); more.Release(); }

        async Task Run(Uri url)
        {
            try
            {
                using (var wait = CancellationTokenSource.CreateLinkedTokenSource(stop.Token)) { wait.CancelAfter(Patience); await ws.ConnectAsync(url, wait.Token).ConfigureAwait(false); } Open = true; var sending = Pour(); var buf = new byte[32768]; int n = 0;
                while (true)
                {
                    var r = await ws.ReceiveAsync(new ArraySegment<byte>(buf, n, buf.Length - n), stop.Token).ConfigureAwait(false); if (r.MessageType == WebSocketMessageType.Close) { Code = (int)(ws.CloseStatus ?? 0); break; }
                    n += r.Count; if (!r.EndOfMessage) { if (n == buf.Length) Array.Resize(ref buf, n * 2); continue; } var m = new byte[n]; Buffer.BlockCopy(buf, 0, m, 0, n); if (n == 2 && m[0] == 24) { Code = 4000 + m[1]; break; } /* refused, and why: proxies swallow close codes */ Inbox.Enqueue(m); n = 0;
                }
            }
            catch (Exception e) { Why = e.GetType().Name + ": " + e.Message; if (Code == 0 && ws.CloseStatus.HasValue) Code = (int)ws.CloseStatus.Value; }
            Open = false; Ended = true; if (!leaving) try { stop.Cancel(); ws.Dispose(); } catch (Exception) { }
        }
        async Task Pour() { try { while (!stop.IsCancellationRequested) { await more.WaitAsync(stop.Token).ConfigureAwait(false); if (outbox.TryDequeue(out var m)) await ws.SendAsync(new ArraySegment<byte>(m), WebSocketMessageType.Binary, true, stop.Token).ConfigureAwait(false); } } catch (Exception) { Drop(); } }
        /// <summary>Says goodbye, so the server takes the fish out at once.</summary>
        public void Leave() { if (leaving) return; leaving = true; Task.Run(async () => { try { if (Open) { Send(new byte[] { 6 }); await Task.Delay(150).ConfigureAwait(false); using var t = new CancellationTokenSource(1500); await ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", t.Token).ConfigureAwait(false); await Task.Delay(300).ConfigureAwait(false); } } catch (Exception) { } try { stop.Cancel(); ws.Dispose(); } catch (Exception) { } Ended = true; }); }
        /// <summary>Cuts the line without a word, as a tunnel would.</summary>
        public void Drop() { try { stop.Cancel(); ws.Abort(); } catch (Exception) { } }
    }
}
