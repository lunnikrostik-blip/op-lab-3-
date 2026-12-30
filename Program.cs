using System;
using System.Collections.Generic;
using System.Linq;

namespace OOPLab3
{
    // =========================================================================
    // 1. ДОМЕННІ МОДЕЛІ (НАСЛІДУВАННЯ З ЛАБОРАТОРНОЇ №2)
    // =========================================================================

    public enum AccountType
    {
        Standard,
        HalfLoss,
        WinStreak
    }

    public abstract class Game
    {
        public string WinnerName { get; }
        public string LoserName { get; }
        protected int BaseRating { get; }
        public abstract string GameType { get; }

        public Game(string winnerName, string loserName, int rating)
        {
            if (rating < 0)
                throw new ArgumentException("Рейтинг гри не може бути від'ємним!");

            WinnerName = winnerName;
            LoserName = loserName;
            BaseRating = rating;
        }

        public abstract int GetGameRating(string playerName);
    }

    public class StandardGame : Game
    {
        public override string GameType => "Стандартна";
        public StandardGame(string winnerName, string loserName, int rating)
            : base(winnerName, loserName, rating) { }

        public override int GetGameRating(string playerName) => BaseRating;
    }

    public class TrainingGame : Game
    {
        public override string GameType => "Тренувальна";
        public TrainingGame(string winnerName, string loserName)
            : base(winnerName, loserName, 0) { }

        public override int GetGameRating(string playerName) => 0;
    }

    public class OnePlayerRatingGame : Game
    {
        private readonly string _ratedPlayerName;
        public override string GameType => "На рейтинг для одного";

        public OnePlayerRatingGame(string winnerName, string loserName, int rating, string ratedPlayerName)
            : base(winnerName, loserName, rating)
        {
            _ratedPlayerName = ratedPlayerName;
        }

        public override int GetGameRating(string playerName) =>
            playerName == _ratedPlayerName ? BaseRating : 0;
    }

    public class GameFactory
    {
        public static Game CreateStandardGame(string winnerName, string loserName, int rating) =>
            new StandardGame(winnerName, loserName, rating);

        public static Game CreateTrainingGame(string winnerName, string loserName) =>
            new TrainingGame(winnerName, loserName);

        public static Game CreateOnePlayerRatingGame(string winnerName, string loserName, int rating, string ratedPlayerName) =>
            new OnePlayerRatingGame(winnerName, loserName, rating, ratedPlayerName);
    }

    public class GameAccount
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        private int _currentRating;
        public virtual AccountType Type => AccountType.Standard;

        public int CurrentRating
        {
            get => _currentRating;
            protected set => _currentRating = value < 1 ? 1 : value;
        }

        public GameAccount(string userName, int initialRating = 100)
        {
            UserName = userName;
            CurrentRating = initialRating;
        }

        protected virtual int CalculateWinRating(int gameRating) => gameRating;
        protected virtual int CalculateLoseRating(int gameRating) => gameRating;

        public virtual int WinGame(Game game)
        {
            if (game == null) throw new ArgumentNullException(nameof(game));
            int ratingChange = CalculateWinRating(game.GetGameRating(UserName));
            CurrentRating += ratingChange;
            return ratingChange;
        }

        public virtual int LoseGame(Game game)
        {
            if (game == null) throw new ArgumentNullException(nameof(game));
            int ratingChange = CalculateLoseRating(game.GetGameRating(UserName));
            CurrentRating -= ratingChange;
            return -ratingChange;
        }
    }

    public class HalfLossAccount : GameAccount
    {
        public override AccountType Type => AccountType.HalfLoss;

        public HalfLossAccount(string userName, int initialRating = 100)
            : base(userName, initialRating) { }

        protected override int CalculateLoseRating(int gameRating) => gameRating / 2;
    }

    public class WinStreakAccount : GameAccount
    {
        public int WinStreak { get; private set; }
        public override AccountType Type => AccountType.WinStreak;

        public WinStreakAccount(string userName, int initialRating = 100, int winStreak = 0)
            : base(userName, initialRating)
        {
            WinStreak = winStreak;
        }

        public override int WinGame(Game game)
        {
            if (game != null && game.GetGameRating(UserName) > 0)
                WinStreak++;
            return base.WinGame(game);
        }

        public override int LoseGame(Game game)
        {
            if (game != null && game.GetGameRating(UserName) > 0)
                WinStreak = 0;
            return base.LoseGame(game);
        }

        protected override int CalculateWinRating(int gameRating)
        {
            int bonus = (gameRating > 0 && WinStreak >= 2) ? 10 : 0;
            return gameRating + bonus;
        }
    }

    // =========================================================================
    // 2. РІВЕНЬ БД: ЧИСТІ СУТНОСТІ (ENTITIES), МАПЕР ТА DBCONTEXT
    // =========================================================================

    public class PlayerEntity
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public AccountType AccountType { get; set; }
        public int CurrentRating { get; set; }
        public int WinStreak { get; set; }
    }

    public class GameEntity
    {
        public int Id { get; set; }
        public string GameType { get; set; }
        public int WinnerId { get; set; }
        public string WinnerName { get; set; }
        public int LoserId { get; set; }
        public string LoserName { get; set; }
        public int WinnerRatingChange { get; set; }
        public int LoserRatingChange { get; set; }
    }

    public static class PlayerMapper
    {
        public static GameAccount ToDomain(PlayerEntity entity)
        {
            GameAccount account;
            switch (entity.AccountType)
            {
                case AccountType.HalfLoss:
                    account = new HalfLossAccount(entity.UserName, entity.CurrentRating);
                    break;
                case AccountType.WinStreak:
                    account = new WinStreakAccount(entity.UserName, entity.CurrentRating, entity.WinStreak);
                    break;
                default:
                    account = new GameAccount(entity.UserName, entity.CurrentRating);
                    break;
            }
            account.Id = entity.Id;
            return account;
        }

        public static PlayerEntity ToEntity(GameAccount account)
        {
            return new PlayerEntity
            {
                Id = account.Id,
                UserName = account.UserName,
                AccountType = account.Type,
                CurrentRating = account.CurrentRating,
                WinStreak = account is WinStreakAccount ws ? ws.WinStreak : 0
            };
        }
    }

    public class DbContext
    {
        public List<PlayerEntity> Players { get; set; }
        public List<GameEntity> Games { get; set; }

        public DbContext()
        {
            Players = new List<PlayerEntity>();
            Games = new List<GameEntity>();
            SeedData();
        }

        private void SeedData()
        {
            Players.Add(new PlayerEntity
            {
                Id = 1,
                UserName = "Олександр",
                AccountType = AccountType.Standard,
                CurrentRating = 100,
                WinStreak = 0
            });

            Players.Add(new PlayerEntity
            {
                Id = 2,
                UserName = "Дмитро",
                AccountType = AccountType.HalfLoss,
                CurrentRating = 100,
                WinStreak = 0
            });
        }
    }

    // =========================================================================
    // 3. РІВЕНЬ REPOSITORY (CRUD)
    // =========================================================================

    public interface IPlayerRepository
    {
        void Create(PlayerEntity player);
        List<PlayerEntity> ReadAll();
        PlayerEntity ReadById(int id);
        void Update(PlayerEntity player);
        void Delete(int id);
    }

    public interface IGameRepository
    {
        void Create(GameEntity game);
        List<GameEntity> ReadAll();
        GameEntity ReadById(int id);
        void Update(GameEntity game);
        void Delete(int id);
    }

    public class PlayerRepository : IPlayerRepository
    {
        private readonly DbContext _context;

        public PlayerRepository(DbContext context)
        {
            _context = context;
        }

        public void Create(PlayerEntity player)
        {
            player.Id = _context.Players.Any() ? _context.Players.Max(p => p.Id) + 1 : 1;
            _context.Players.Add(player);
        }

        public List<PlayerEntity> ReadAll() => _context.Players;

        public PlayerEntity ReadById(int id) => _context.Players.FirstOrDefault(p => p.Id == id);

        public void Update(PlayerEntity player)
        {
            var existing = ReadById(player.Id);
            if (existing != null)
            {
                existing.UserName = player.UserName;
                existing.AccountType = player.AccountType;
                existing.CurrentRating = player.CurrentRating;
                existing.WinStreak = player.WinStreak;
            }
        }

        public void Delete(int id)
        {
            var existing = ReadById(id);
            if (existing != null) _context.Players.Remove(existing);
        }
    }

    public class GameRepository : IGameRepository
    {
        private readonly DbContext _context;

        public GameRepository(DbContext context)
        {
            _context = context;
        }

        public void Create(GameEntity game)
        {
            game.Id = _context.Games.Any() ? _context.Games.Max(g => g.Id) + 1 : 1;
            _context.Games.Add(game);
        }

        public List<GameEntity> ReadAll() => _context.Games;

        public GameEntity ReadById(int id) => _context.Games.FirstOrDefault(g => g.Id == id);

        public void Update(GameEntity game)
        {
            var existing = ReadById(game.Id);
            if (existing != null)
            {
                existing.GameType = game.GameType;
                existing.WinnerRatingChange = game.WinnerRatingChange;
                existing.LoserRatingChange = game.LoserRatingChange;
            }
        }

        public void Delete(int id)
        {
            var existing = ReadById(id);
            if (existing != null) _context.Games.Remove(existing);
        }
    }

    // =========================================================================
    // 4. РІВЕНЬ SERVICE (БІЗНЕС-ЛОГІКА)
    // =========================================================================

    public interface IPlayerService
    {
        PlayerEntity CreateAccount(GameAccount account);
        List<PlayerEntity> ReadAccounts();
        PlayerEntity ReadAccountById(int id);
    }

    public interface IGameService
    {
        void CreateGame(int winnerId, int loserId, Game game);
        List<GameEntity> ReadGames();
        List<GameEntity> ReadPlayerGamesByPlayerId(int playerId);
    }

    public class PlayerService : IPlayerService
    {
        private readonly IPlayerRepository _playerRepository;

        public PlayerService(IPlayerRepository playerRepository)
        {
            _playerRepository = playerRepository;
        }

        public PlayerEntity CreateAccount(GameAccount account)
        {
            var entity = PlayerMapper.ToEntity(account);
            _playerRepository.Create(entity);
            account.Id = entity.Id;
            return entity;
        }

        public List<PlayerEntity> ReadAccounts() => _playerRepository.ReadAll();

        public PlayerEntity ReadAccountById(int id) => _playerRepository.ReadById(id);
    }

    public class GameService : IGameService
    {
        private readonly IGameRepository _gameRepository;
        private readonly IPlayerRepository _playerRepository;

        public GameService(IGameRepository gameRepository, IPlayerRepository playerRepository)
        {
            _gameRepository = gameRepository;
            _playerRepository = playerRepository;
        }

        public void CreateGame(int winnerId, int loserId, Game game)
        {
            var winnerEntity = _playerRepository.ReadById(winnerId);
            var loserEntity = _playerRepository.ReadById(loserId);

            if (winnerEntity == null || loserEntity == null)
                throw new ArgumentException("Одного з гравців не знайдено в базі даних!");

            // Відновлюємо доменні об'єкти з їхньою поліморфною поведінкою
            GameAccount winner = PlayerMapper.ToDomain(winnerEntity);
            GameAccount loser = PlayerMapper.ToDomain(loserEntity);

            // Проводимо гру
            int winnerChange = winner.WinGame(game);
            int loserChange = loser.LoseGame(game);

            // Зберігаємо оновлений стан гравців у БД
            _playerRepository.Update(PlayerMapper.ToEntity(winner));
            _playerRepository.Update(PlayerMapper.ToEntity(loser));

            // Записуємо гру в БД
            var gameEntity = new GameEntity
            {
                GameType = game.GameType,
                WinnerId = winner.Id,
                WinnerName = winner.UserName,
                LoserId = loser.Id,
                LoserName = loser.UserName,
                WinnerRatingChange = winnerChange,
                LoserRatingChange = loserChange
            };
            _gameRepository.Create(gameEntity);
        }

        public List<GameEntity> ReadGames() => _gameRepository.ReadAll();

        public List<GameEntity> ReadPlayerGamesByPlayerId(int playerId) =>
            _gameRepository.ReadAll()
                .Where(g => g.WinnerId == playerId || g.LoserId == playerId)
                .ToList();
    }

    // =========================================================================
    // 5. ДЕМОНСТРАЦІЯ РОБОТИ
    // =========================================================================

    class Program
    {
        static void Main(string[] args)
        {
            DbContext dbContext = new DbContext();
            IPlayerRepository playerRepo = new PlayerRepository(dbContext);
            IGameRepository gameRepo = new GameRepository(dbContext);

            IPlayerService playerService = new PlayerService(playerRepo);
            IGameService gameService = new GameService(gameRepo, playerRepo);

            // 1. Створення гравця через сервіс (перші два вже завантажені в DbContext)
            var ivan = playerService.CreateAccount(new WinStreakAccount("Іван", 100));

            // 2. Вивід усіх гравців до ігор
            Console.WriteLine("=== Список усіх гравців (до ігор) ===");
            PrintPlayers(playerService.ReadAccounts());

            // 3. Проведення ігор з автоматичним записом у БД
            var alex = playerService.ReadAccountById(1);
            var dmitry = playerService.ReadAccountById(2);

            gameService.CreateGame(alex.Id, dmitry.Id, GameFactory.CreateStandardGame(alex.UserName, dmitry.UserName, 20));
            gameService.CreateGame(ivan.Id, alex.Id, GameFactory.CreateTrainingGame(ivan.UserName, alex.UserName));
            gameService.CreateGame(ivan.Id, dmitry.Id, GameFactory.CreateStandardGame(ivan.UserName, dmitry.UserName, 20));
            gameService.CreateGame(ivan.Id, alex.Id, GameFactory.CreateStandardGame(ivan.UserName, alex.UserName, 20)); // +10 бонус за серію
            gameService.CreateGame(alex.Id, dmitry.Id, GameFactory.CreateOnePlayerRatingGame(alex.UserName, dmitry.UserName, 30, alex.UserName));

            // 4. Вивід усіх ігор із БД
            Console.WriteLine("\n=== Усі ігри в базі даних ===");
            PrintGames(gameService.ReadGames());

            // 5. Вивід ігор конкретного гравця
            Console.WriteLine($"\n=== Ігри конкретного гравця: {ivan.UserName} (ID: {ivan.Id}) ===");
            PrintGames(gameService.ReadPlayerGamesByPlayerId(ivan.Id));

            // 6. Підсумковий список гравців з оновленим рейтингом
            Console.WriteLine("\n=== Список усіх гравців (після ігор) ===");
            PrintPlayers(playerService.ReadAccounts());
        }

        static void PrintPlayers(List<PlayerEntity> players)
        {
            foreach (var p in players)
            {
                Console.WriteLine($"ID: {p.Id} | Ім'я: {p.UserName} | Тип: {p.AccountType} | Рейтинг: {p.CurrentRating}");
            }
        }

        static void PrintGames(List<GameEntity> games)
        {
            foreach (var g in games)
            {
                Console.WriteLine($"ID: {g.Id} | Тип: {g.GameType} | Переможець: {g.WinnerName} (+{g.WinnerRatingChange}) | Переможений: {g.LoserName} ({g.LoserRatingChange})");
            }
        }
    }
}
