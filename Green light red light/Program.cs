using System;
using System.Threading.Tasks;


namespace Green_light_red_light
{
    public class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("Starting Red Light / Green Light simulation");
            var game = new Game();
            await game.RunAsync();
            Console.WriteLine("Press any key to exit");
            Console.ReadKey();
        }
    }
}
