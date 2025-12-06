using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Green_light_red_light
{
    public class Game
    {
        private readonly LightController _lightController = new LightController();
        private readonly List<Player> _players = new List<Player>();
        private readonly List<Player> _phase1Survivors = new List<Player>();
        private readonly List<Player> _phase2Survivors = new List<Player>();
        private readonly object _sync = new object();
        private readonly Random _random = new Random();

        private readonly Dictionary<Guid, int> _scores = new Dictionary<Guid, int>();
        private string _title = "Red Light Green Light";
        private bool _printedFinal;
        private int _maxPlayers;

        public async Task RunAsync()
        {
            InitializePlayers(100);

            _lightController.LightChanged += LightControllerOnLightChanged;
            _lightController.Start();

            await RunPhase1();
            await RunPhase2();

            _lightController.Stop();

            if (!_printedFinal)
            {
                Console.WriteLine("Game finished but result was not fully calculated.");
            }
        }

        private void InitializePlayers(int count)
        {
            _players.Clear();
            _maxPlayers = count;
            for (int i = 1; i <= count; i++)
            {
                var p = new Player("Player " + i, _lightController, _random);
                p.StatusChanged += OnPlayerStatusChanged;
                _players.Add(p);
            }
        }

        private void LightControllerOnLightChanged(LightColor color)
        {
            Console.WriteLine("Light changed to: " + color);
        }

        private void OnPlayerStatusChanged(Player player)
        {
            lock (_sync)
            {
                if (!_scores.ContainsKey(player.Id))
                    _scores[player.Id] = 0;
                _scores[player.Id] = player.Position;
            }
        }

        private async Task RunPhase1()
        {
            Console.WriteLine("Phase 1 started");

            var cts = new CancellationTokenSource();
            var tasks = new List<Task>();

            foreach (var player in _players)
            {
                player.ResetForPhase(100);
                var t = Task.Run(() => player.RunAsync(100, cts.Token));
                tasks.Add(t);
            }

            var winners = new List<Player>();
            var allTasks = tasks.ToList();

            while (winners.Count < 10 && tasks.Count > 0)
            {
                var finished = await Task.WhenAny(tasks);
                tasks.Remove(finished);

                var justFinished = _players
                    .Where(p => p.Finished && !winners.Contains(p))
                    .ToList();

                foreach (var p in justFinished)
                {
                    winners.Add(p);
                    if (winners.Count >= 10)
                        break;
                }
            }

            cts.Cancel();

            var closest = _players
                .OrderByDescending(p => p.Position)
                .Take(10)
                .ToList();

            foreach (var player in _players)
            {
                if (!closest.Contains(player))
                {
                    player.Kill();
                }
            }

            _phase1Survivors.Clear();
            _phase1Survivors.AddRange(closest);

            Console.WriteLine("Phase 1 survivors:");
            foreach (var p in _phase1Survivors)
            {
                Console.WriteLine(p);
            }

            try
            {
                await Task.WhenAll(allTasks);
            }
            catch
            {
            }
        }

        private async Task RunPhase2()
        {
            if (_phase1Survivors.Count == 0)
            {
                Console.WriteLine("No survivors from phase 1, game over.");
                return;
            }

            Console.WriteLine();
            Console.WriteLine("Phase 2 started");

            foreach (var p in _phase1Survivors)
            {
                p.ResetForPhase(200);
            }

            var durationSeconds = 15;
            var timerCts = new CancellationTokenSource(TimeSpan.FromSeconds(durationSeconds));
            var phaseCts = new CancellationTokenSource();
            var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(timerCts.Token, phaseCts.Token);

            var tasks = new List<Task>();

            foreach (var player in _phase1Survivors)
            {
                var t = Task.Run(() => player.RunAsync(200, linkedCts.Token));
                tasks.Add(t);
            }

            bool allReachedTarget = false;

            try
            {
                await Task.WhenAll(tasks);
                allReachedTarget = _phase1Survivors.All(p => p.Finished && !p.IsDead);
            }
            catch
            {
                allReachedTarget = _phase1Survivors.All(p => p.Finished && !p.IsDead);
            }

            if (timerCts.IsCancellationRequested && !allReachedTarget)
            {
                Console.WriteLine("Time is up. At least one player failed to reach the goal.");
                Console.WriteLine("Game result: LOSING");
            }
            else if (allReachedTarget)
            {
                Console.WriteLine("All survivors reached the target in time.");
                Console.WriteLine("Game result: WINNING");
            }
            else
            {
                Console.WriteLine("Game ended unexpectedly, some players may still be running.");
            }

            _phase2Survivors.Clear();
            _phase2Survivors.AddRange(_phase1Survivors.Where(p => p.Finished && !p.IsDead));

            Console.WriteLine("Phase 2 survivors:");
            foreach (var p in _phase2Survivors)
            {
                Console.WriteLine(p);
            }

            _printedFinal = true;
        }
    }
}
