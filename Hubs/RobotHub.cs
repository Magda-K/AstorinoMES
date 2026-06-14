using Microsoft.AspNetCore.SignalR;
using AstorinoMES.Services;

namespace AstorinoMES.Hubs
{
    /// <summary>
    /// SignalR Hub do strumieniowania danych robota w czasie rzeczywistym.
    /// Dane z MES (Python) -> C# MesService -> SignalR -> przeglądarka (Chart.js)
    /// </summary>
    public class RobotHub : Hub
    {
        private readonly MesService _mes;

        public RobotHub(MesService mes)
        {
            _mes = mes;
        }

        public async Task RequestStats()
        {
            if (!_mes.IsConnected)
            {
                await Clients.Caller.SendAsync("RobotDisconnected");
                return;
            }

            var stats = await _mes.GetStatsAsync();
            if (stats != null)
                await Clients.Caller.SendAsync("ReceiveStats", stats);
        }

        public override async Task OnConnectedAsync()
        {
            await Clients.Caller.SendAsync("ConnectionStatus", _mes.IsConnected);
            await base.OnConnectedAsync();
        }
    }
}
