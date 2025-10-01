using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Collections.Concurrent;
using System.Globalization;
using UnityEngine;

public class UdpListener : MonoBehaviour
{
    [Header("UDP Settings")]
    [Tooltip("Port Unity listens on (your WinForms app sends to this).")]
    public int listenPort = 8889;

    [Tooltip("Optional: print raw packets even if parsed.")]
    public bool logRawPackets = true;

    [Header("Pressure values")]
    [Tooltip("Latest raw pressure from UDP packets.")]
    public float currentPressure;

    [Tooltip("Exponential moving average of pressure (smoother).")]
    public float smoothedPressure;

    [Range(0.01f, 0.5f)]
    [Tooltip("Lower = smoother, more lag. Try 0.1–0.2.")]
    public float emaAlpha = 0.15f;

    [Tooltip("Player will read smoothedPressure if true, else currentPressure.")]
    public bool useSmoothedPressure = true;

    [NonSerialized] public bool hasPressure = false;

    private UdpClient _udp;
    private Thread _recvThread;
    private volatile bool _running;

    private readonly ConcurrentQueue<string> _inbox = new ConcurrentQueue<string>();

    void Start()
    {
        // Initialize to something sane so nothing is NaN before first packet
        currentPressure = 0f;
        smoothedPressure = 0f;
        hasPressure = false;

        try
        {
            _udp = new UdpClient(listenPort);
            _udp.Client.ReceiveTimeout = 0;
            _running = true;

            _recvThread = new Thread(ReceiveLoop) { IsBackground = true, Name = "UDP-ReceiveLoop" };
            _recvThread.Start();

            Debug.Log($"[UDP] Listening on 127.0.0.1:{listenPort}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UDP] Failed to bind port {listenPort}: {ex.Message}");
        }
    }

    void Update()
    {
        while (_inbox.TryDequeue(out var msg))
        {
            if (logRawPackets) Debug.Log($"[UDP] {msg}");

            if (msg.StartsWith("PRESSURE:", StringComparison.OrdinalIgnoreCase))
            {
                // Parse with invariant culture to avoid comma/point drama
                var s = msg.Substring(9).Trim();
                if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var pressure))
                {
                    currentPressure = pressure;

                    if (!hasPressure)
                    {
                        smoothedPressure = pressure; // seed EMA
                        hasPressure = true;
                    }
                    else
                    {
                        smoothedPressure = Mathf.Lerp(smoothedPressure, pressure, emaAlpha);
                    }
                }
            }
            else if (msg.StartsWith("FINGER_DISTANCE:", StringComparison.OrdinalIgnoreCase))
            {
                if (int.TryParse(msg.Substring(16), NumberStyles.Integer, CultureInfo.InvariantCulture, out var dist))
                    Debug.Log($"[UDP] Finger distance = {dist}");
            }
            else if (msg.StartsWith("MATERIAL_CONSTANT:", StringComparison.OrdinalIgnoreCase))
            {
                if (int.TryParse(msg.Substring(18), NumberStyles.Integer, CultureInfo.InvariantCulture, out var mc))
                    Debug.Log($"[UDP] Material constant = {mc}");
            }
        }
    }

    private void ReceiveLoop()
    {
        var any = new IPEndPoint(IPAddress.Any, listenPort);

        while (_running)
        {
            try
            {
                byte[] data = _udp.Receive(ref any);
                string text = Encoding.ASCII.GetString(data);
                _inbox.Enqueue(text);
            }
            catch (SocketException)
            {
                if (!_running) break;
                Thread.Sleep(1);
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[UDP] Receive error: {ex.Message}");
                Thread.Sleep(5);
            }
        }
    }

    void OnDestroy()
    {
        _running = false;
        try { _udp?.Close(); } catch { }
        _udp = null;

        if (_recvThread != null && _recvThread.IsAlive)
        {
            try { _recvThread.Join(100); } catch { }
            if (_recvThread.IsAlive) _recvThread.Interrupt();
        }
    }
}
