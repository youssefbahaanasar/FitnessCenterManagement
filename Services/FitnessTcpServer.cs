using FitnessCenterManagement.Data;
using System.Collections.Generic;
using System.Data;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace FitnessCenterManagement.Services;

public sealed class FitnessTcpServer : IAsyncDisposable
{
    private readonly object _clientsLock = new();
    private readonly object _lifecycleLock = new();
    private readonly Dictionary<int, TcpClient> _clients = new();
    private readonly List<Task> _clientTasks = new();
    private readonly IProgress<NetworkServerUpdate> _progress;
    private readonly FitnessDataService _data = new();
    private TcpListener? _listener;
    private CancellationTokenSource? _lifetime;
    private Task? _acceptTask;
    private Task? _stopTask;
    private int _nextClientId;

    public FitnessTcpServer(IProgress<NetworkServerUpdate> progress) => _progress = progress;

    public bool IsRunning => _listener != null;

    public Task StartAsync(int port)
    {
        lock (_lifecycleLock)
        {
            if (_listener != null) throw new InvalidOperationException("The server is already running.");
            var listener = new TcpListener(IPAddress.Any, port);
            listener.Start();
            _lifetime = new CancellationTokenSource();
            _listener = listener;
            _stopTask = null;
            Publish("Listening", $"Server listening on port {port}.");
            _acceptTask = AcceptClientsAsync(listener, _lifetime.Token);
            return Task.CompletedTask;
        }
    }

    private async Task AcceptClientsAsync(TcpListener listener, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            TcpClient client;
            try { client = await listener.AcceptTcpClientAsync(cancellationToken).ConfigureAwait(false); }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { break; }
            catch (SocketException) when (cancellationToken.IsCancellationRequested) { break; }
            catch (ObjectDisposedException) when (cancellationToken.IsCancellationRequested) { break; }
            catch (SocketException ex)
            {
                Publish("Error", $"Listener stopped unexpectedly: {ex.Message}");
                break;
            }

            int id = Interlocked.Increment(ref _nextClientId);
            Task handler;
            lock (_clientsLock)
            {
                _clients.Add(id, client);
                _clientTasks.RemoveAll(task => task.IsCompleted);
                handler = HandleClientAsync(id, client, cancellationToken);
                _clientTasks.Add(handler);
            }
            Publish("Listening", $"Client {id} connected from {client.Client.RemoteEndPoint}.");
        }
    }

    private async Task HandleClientAsync(int id, TcpClient client, CancellationToken cancellationToken)
    {
        try
        {
            using NetworkStream stream = client.GetStream();
            using var reader = new NetworkStreamLineReader(stream);
            while (!cancellationToken.IsCancellationRequested)
            {
                string? line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
                if (line == null) break;

                NetworkPacket? request = JsonSerializer.Deserialize<NetworkPacket>(line);
                NetworkPacket response;
                if (request?.Type == "MEMBER_STATUS" && !string.IsNullOrWhiteSpace(request.Phone))
                {
                    try
                    {
                        DataTable status = await _data.GetNetworkMemberStatusAsync(request.Phone.Trim()).ConfigureAwait(false);
                        DataTable plans = await _data.GetMemberWorkoutPlansAsync(request.Phone.Trim()).ConfigureAwait(false);
                        response = CreateStatusResponse(status, plans);
                        Publish("Listening", $"Client {id} requested membership status for {MaskPhone(request.Phone)}.");
                    }
                    catch (Exception ex)
                    {
                        response = new NetworkPacket("ERROR", Status: "Database error", Details: "The server could not read the membership database.");
                        Publish("Listening", $"Membership lookup failed for client {id}: {ex.Message}");
                    }
                }
                else
                    response = new NetworkPacket("ERROR", Status: "Invalid request", Details: "Send a MEMBER_STATUS request with a phone number.");

                string json = JsonSerializer.Serialize(response);
                await NetworkStreamProtocol.WriteLineAsync(stream, json, cancellationToken).ConfigureAwait(false);
                Publish("Listening", $"Response sent to client {id}.");
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { /* Normal server shutdown. */ }
        catch (IOException ex) { Publish("Listening", $"Client {id} disconnected: {ex.Message}"); }
        catch (SocketException ex) { Publish("Listening", $"Client {id} network error: {ex.Message}"); }
        catch (JsonException ex) { Publish("Listening", $"Client {id} sent invalid data: {ex.Message}"); }
        catch (Exception ex) { Publish("Listening", $"Client {id} request failed: {ex.Message}"); }
        finally
        {
            client.Dispose();
            lock (_clientsLock) _clients.Remove(id);
            Publish("Listening", $"Client {id} disconnected.");
        }
    }

    private static NetworkPacket CreateStatusResponse(DataTable rows, DataTable plans)
    {
        if (rows.Rows.Count == 0)
            return new NetworkPacket("MEMBER_STATUS_RESULT", Status: "Not found", Details: "No member matches that phone number.");

        DataRow member = rows.Rows[0];
        string name = Convert.ToString(member["FullName"]) ?? "Member";
        string status;
        string details;
        if (!Convert.ToBoolean(member["MemberIsActive"]))
        {
            status = "Inactive";
            details = $"{name} has an inactive member account.";
        }
        else if (member["SubscriptionId"] == DBNull.Value)
        {
            status = "No current subscription";
            details = $"{name} has no current subscription.";
        }
        else if (!Convert.ToBoolean(member["SubscriptionIsActive"]) || !Convert.ToBoolean(member["PlanIsActive"]))
        {
            status = "Inactive";
            details = $"{name}'s subscription or plan is inactive.";
        }
        else
        {
            DateTime start = Convert.ToDateTime(member["StartDate"]);
            DateTime end = Convert.ToDateTime(member["EndDate"]);
            if (Convert.ToBoolean(member["IsUpcoming"]))
            {
                status = "Upcoming";
                details = $"{name}: {member["PlanName"]}, starts {start:dd-MMM-yyyy}.";
            }
            else if (Convert.ToBoolean(member["IsExpired"]))
            {
                status = "Expired";
                details = $"{name}: {member["PlanName"]}, expired {end:dd-MMM-yyyy}.";
            }
            else
            {
                status = "Active";
                details = $"{name}: {member["PlanName"]}, valid through {end:dd-MMM-yyyy}.";
            }
        }

        WorkoutPlanInfo[] workoutPlans = plans.Rows.Cast<DataRow>()
            .Select(row => new WorkoutPlanInfo(
                Convert.ToString(row["Title"]) ?? "Workout plan",
                Convert.ToString(row["Details"]) ?? string.Empty,
                Convert.ToString(row["TrainerName"]) ?? string.Empty,
                Convert.ToDateTime(row["StartDate"]),
                Convert.ToDateTime(row["EndDate"])))
            .ToArray();

        return new NetworkPacket("MEMBER_STATUS_RESULT", Status: status, Details: details,
            MemberName: name,
            StartDate: member["StartDate"] == DBNull.Value ? null : Convert.ToDateTime(member["StartDate"]),
            EndDate: member["EndDate"] == DBNull.Value ? null : Convert.ToDateTime(member["EndDate"]),
            WorkoutPlans: workoutPlans);
    }

    private void Publish(string status, string message)
    {
        string[] clients;
        lock (_clientsLock)
            clients = _clients.Select(entry => $"Client {entry.Key} — {entry.Value.Client.RemoteEndPoint}").ToArray();
        _progress.Report(new NetworkServerUpdate(status, message, clients));
    }

    private static string MaskPhone(string phone) => phone.Length < 4 ? "****" : $"***{phone[^4..]}";

    public Task StopAsync()
    {
        lock (_lifecycleLock) return _stopTask ??= StopCoreAsync();
    }

    private async Task StopCoreAsync()
    {
        TcpListener? listener = _listener;
        CancellationTokenSource? lifetime = _lifetime;
        if (listener == null || lifetime == null) return;
        lifetime.Cancel();
        listener.Stop();

        TcpClient[] clients;
        lock (_clientsLock) clients = _clients.Values.ToArray();
        foreach (TcpClient client in clients) client.Dispose();

        if (_acceptTask != null)
        {
            try { await _acceptTask.ConfigureAwait(false); }
            catch (OperationCanceledException) { }
        }
        Task[] handlers;
        lock (_clientsLock) handlers = _clientTasks.ToArray();
        try { await Task.WhenAll(handlers).ConfigureAwait(false); }
        catch (Exception ex) { Publish("Stopped", $"A client handler ended unexpectedly during shutdown: {ex.Message}"); }

        lock (_clientsLock) { _clients.Clear(); _clientTasks.Clear(); }
        lock (_lifecycleLock)
        {
            _listener = null;
            _acceptTask = null;
            _lifetime = null;
        }
        lifetime.Dispose();
        Publish("Stopped", "Server stopped.");
    }

    public async ValueTask DisposeAsync() => await StopAsync().ConfigureAwait(false);
}
