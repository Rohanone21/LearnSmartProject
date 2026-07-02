using Microsoft.AspNetCore.SignalR;

namespace SignalR_Service
{
    public class NotificationHub:Hub
    {
       


        public async Task SendNotification(string sender,string receiver,string text)
        {
            await Clients.All.SendAsync("ReceiveNotification", sender, receiver, text,DateTime.Now.ToString("hh:mm tt"));

        }


    }
}
