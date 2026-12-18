using SFML.Graphics;
using SFML.Window;
using SFML.System;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace CheckersGame
{
    public enum GameState
    {
        Menu,
        ModeSelect,   // ← новое: выбор 1 или 2 игроков
        Difficulty,
        Settings,
        About,
        ExitConfirm,
        Playing,
        Paused,
        GameOver,
        Stats
    }

    public enum Theme
    {
        Light,
        Dark
    }

    public class MenuButton
    {
        public RectangleShape Shape;
        public Text Label;
        public string Action;

        public MenuButton(float x, float y, float width, float height, string text, string action, Font font)
        {
            Shape = new RectangleShape(new Vector2f(width, height));
            Shape.Position = new Vector2f(x, y);
            Shape.FillColor = new Color(60, 60, 60);
            Shape.OutlineColor = new Color(200, 200, 200);
            Shape.OutlineThickness = 2;

            Label = new Text(text, font, 28);
            Label.Position = new Vector2f(x + 20, y + 15);
            Label.FillColor = Color.White;

            Action = action;
        }

        public bool IsHovered(Vector2f mousePos)
        {
            return mousePos.X >= Shape.Position.X &&
                   mousePos.X <= Shape.Position.X + Shape.Size.X &&
                   mousePos.Y >= Shape.Position.Y &&
                   mousePos.Y <= Shape.Position.Y + Shape.Size.Y;
        }

        public void Draw(RenderWindow window)
        {
            window.Draw(Shape);
            window.Draw(Label);
        }
    }

    public class Program
    {
        const int CELL = 100;
        const int PAD = 50;
        const int BOT_PLAYER = 2;
        const float ANIM_DURATION = 400;

        // Ключ AES-256: ровно 32 байта. IV: ровно 16 байт.
        static readonly byte[] AES_KEY = Encoding.UTF8.GetBytes("CheckersGameAES256KeyForScores!!");
        static readonly byte[] AES_IV = Encoding.UTF8.GetBytes("CheckersIV2026!!");

        static List<MenuButton> menuButtons = new List<MenuButton>();
        static List<MenuButton> difficultyButtons = new List<MenuButton>();
        static List<MenuButton> modeButtons = new List<MenuButton>();  // ← новое

        static string playerName = "Игрок";
        static string player2Name = "Игрок 2";  // ← новое
        static string currentInput = "";
        static int inputMode = 0; // 0 - нет ввода, 1 - ввод имени первого, 2 - ввод имени второго
        static bool isTwoPlayer = false;  // ← новое: true если режим 2 игрока

        static bool botThinking = false;
        static Stopwatch botDelay = new Stopwatch();

        static bool isAnimating = false;
        static float animFromX = 0, animFromY = 0;
        static float animToX = 0, animToY = 0;
        static float animProgress = 0;
        static int animPieceValue = 0;
        static Stopwatch animTimer = new Stopwatch();

        static BotDifficulty botDifficulty = BotDifficulty.Medium;
        static Theme currentTheme = Theme.Light;

        static int movesMade = 0;
        static int piecesCaptured = 0;

        static Color boardLightColor = new Color(240, 217, 181);
        static Color boardDarkColor = new Color(60, 40, 20);
        static Color backgroundColor = new Color(119, 149, 86);
        static Color frameColor = new Color(101, 67, 33);
        static Color borderColor = new Color(212, 175, 55);
        static Color textColor = new Color(240, 217, 181);

        public static void Main()
        {
            var board = new Board();
            board.SetupBoard();

            var window = new RenderWindow(new VideoMode(900, 900), "English Checkers", Styles.Close);
            window.Closed += (s, e) => window.Close();
            window.SetFramerateLimit(60);

            window.SetView(new View(new FloatRect(0, 0, 900, 900)));

            Font font = new Font("assets/Roboto-Regular.ttf");
            LoadTheme();

            int currentTurn = 1;
            int selectedX = -1, selectedY = -1;
            var validMoves = new List<Move>();
            int gameOver = -1;
            var timer = new Stopwatch();

            GameState gameState = GameState.Menu;

            menuButtons.Clear();
            menuButtons.Add(new MenuButton(300, 250, 300, 60, "Начать игру", "start", font));
            menuButtons.Add(new MenuButton(300, 330, 300, 60, "Сложность", "difficulty", font));
            menuButtons.Add(new MenuButton(300, 410, 300, 60, "Настройки", "settings", font));
            menuButtons.Add(new MenuButton(300, 490, 300, 60, "Статистика", "stats", font));
            menuButtons.Add(new MenuButton(300, 570, 300, 60, "О создателях", "about", font));
            menuButtons.Add(new MenuButton(300, 650, 300, 60, "Выход", "exit", font));

            difficultyButtons.Clear();
            difficultyButtons.Add(new MenuButton(300, 300, 300, 60, "Новичок", "diff_easy", font));
            difficultyButtons.Add(new MenuButton(300, 380, 300, 60, "Средний", "diff_medium", font));
            difficultyButtons.Add(new MenuButton(300, 460, 300, 60, "Продвинутый", "diff_hard", font));
            difficultyButtons.Add(new MenuButton(300, 540, 300, 60, "Назад", "diff_back", font));

            // ← новое: кнопки выбора режима
            modeButtons.Clear();
            modeButtons.Add(new MenuButton(300, 300, 300, 60, "1 игрок (против бота)", "mode_1player", font));
            modeButtons.Add(new MenuButton(300, 380, 300, 60, "2 игрока (кооператив)", "mode_2player", font));
            modeButtons.Add(new MenuButton(300, 460, 300, 60, "Назад", "mode_back", font));

            window.TextEntered += (s, e) =>
            {
                if (gameState == GameState.Settings && inputMode > 0)
                {
                    char c = e.Unicode[0];
                    if (char.IsLetterOrDigit(c) || c == ' ' || c == '_' || c == '-')
                    {
                        if (currentInput.Length < 20)
                            currentInput += c;
                    }
                }
            };

            window.MouseButtonPressed += (s, e) =>
            {
                if (e.Button != Mouse.Button.Left) return;
                var mp = Mouse.GetPosition(window);
                Vector2f mousePos = new Vector2f(mp.X, mp.Y);

                if (gameState == GameState.Menu)
                {
                    foreach (var button in menuButtons)
                    {
                        if (button.IsHovered(mousePos))
                        {
                            if (button.Action == "start")
                            {
                                gameState = GameState.ModeSelect;  // ← изменено
                            }
                            else if (button.Action == "difficulty")
                            {
                                gameState = GameState.Difficulty;
                            }
                            else if (button.Action == "settings")
                            {
                                inputMode = 1;
                                currentInput = playerName;
                                gameState = GameState.Settings;
                            }
                            else if (button.Action == "stats")
                            {
                                gameState = GameState.Stats;
                            }
                            else if (button.Action == "about")
                            {
                                gameState = GameState.About;
                            }
                            else if (button.Action == "exit")
                            {
                                gameState = GameState.ExitConfirm;
                            }
                            break;
                        }
                    }
                }
                // ← новое: обработка экрана ModeSelect
                else if (gameState == GameState.ModeSelect)
                {
                    foreach (var button in modeButtons)
                    {
                        if (button.IsHovered(mousePos))
                        {
                            if (button.Action == "mode_1player")
                            {
                                isTwoPlayer = false;
                                movesMade = 0;
                                piecesCaptured = 0;
                                board.SetupBoard();
                                currentTurn = 1;
                                selectedX = selectedY = -1;
                                validMoves.Clear();
                                gameOver = -1;
                                botThinking = false;
                                isAnimating = false;
                                timer.Restart();
                                gameState = GameState.Playing;
                            }
                            else if (button.Action == "mode_2player")
                            {
                                isTwoPlayer = true;
                                inputMode = 2; // запрос имени второго игрока
                                currentInput = player2Name;
                                gameState = GameState.Settings;
                            }
                            else if (button.Action == "mode_back")
                            {
                                gameState = GameState.Menu;
                            }
                            break;
                        }
                    }
                }
                else if (gameState == GameState.Difficulty)
                {
                    foreach (var button in difficultyButtons)
                    {
                        if (button.IsHovered(mousePos))
                        {
                            if (button.Action == "diff_easy") botDifficulty = BotDifficulty.Easy;
                            else if (button.Action == "diff_medium") botDifficulty = BotDifficulty.Medium;
                            else if (button.Action == "diff_hard") botDifficulty = BotDifficulty.Hard;
                            else if (button.Action == "diff_back") gameState = GameState.Menu;
                            break;
                        }
                    }
                }
                else if (gameState == GameState.Settings)
                {
                    // Поле ввода имени первого игрока (x: 250-650, y: 220-270)
                    if (mousePos.X >= 250 && mousePos.X <= 650 && mousePos.Y >= 220 && mousePos.Y <= 270)
                    {
                        inputMode = 1;
                        currentInput = playerName;
                    }
                    // Поле второго имени (x: 250-650, y: 340-390) - только для 2 игроков
                    else if (isTwoPlayer && mousePos.X >= 250 && mousePos.X <= 650 && mousePos.Y >= 340 && mousePos.Y <= 390)
                    {
                        inputMode = 2;
                        currentInput = player2Name;
                    }
                    // Кнопка смены темы (x: 300-600, y: 450-510)
                    else if (mousePos.X >= 300 && mousePos.X <= 600 && mousePos.Y >= 450 && mousePos.Y <= 510)
                    {
                        currentTheme = (currentTheme == Theme.Light) ? Theme.Dark : Theme.Light;
                        ApplyTheme();
                    }
                    // Кнопка Сохранить (x: 300-600, y: 540-600)
                    else if (mousePos.X >= 300 && mousePos.X <= 600 && mousePos.Y >= 540 && mousePos.Y <= 600)
                    {
                        if (inputMode == 1)
                            playerName = currentInput.Length > 0 ? currentInput : "Игрок 1";
                        else if (inputMode == 2)
                            player2Name = currentInput.Length > 0 ? currentInput : "Игрок 2";
                        else
                        {
                            playerName = currentInput.Length > 0 ? currentInput : "Игрок";
                        }
                        SaveTheme();
                        inputMode = 0;
                        gameState = GameState.Menu;
                    }
                }
                else if (gameState == GameState.ExitConfirm)
                {
                    if (mousePos.X >= 300 && mousePos.X <= 440 && mousePos.Y >= 450 && mousePos.Y <= 510)
                    {
                        window.Close();
                    }
                    else if (mousePos.X >= 460 && mousePos.X <= 600 && mousePos.Y >= 450 && mousePos.Y <= 510)
                    {
                        gameState = GameState.Menu;
                    }
                }
                else if (gameState == GameState.Stats)
                {
                    if (mousePos.X >= 300 && mousePos.X <= 600 && mousePos.Y >= 700 && mousePos.Y <= 760)
                    {
                        gameState = GameState.Menu;
                    }
                }
                else if (gameState == GameState.About)
                {
                    if (mousePos.X >= 300 && mousePos.X <= 600 && mousePos.Y >= 600 && mousePos.Y <= 660)
                    {
                        gameState = GameState.Menu;
                    }
                }
                else if (gameState == GameState.Playing)
                {
                    if (mousePos.X >= 800 && mousePos.X <= 890 && mousePos.Y >= 8 && mousePos.Y <= 42)
                    {
                        isAnimating = false;
                        botThinking = false;
                        selectedX = selectedY = -1;
                        validMoves.Clear();
                        gameState = GameState.Menu;
                        return;
                    }

                    if (gameOver != -1) return;
                    if (currentTurn != 1 || botThinking || isAnimating) return;

                    if (mp.X < PAD || mp.X >= PAD + 8 * CELL || mp.Y < PAD || mp.Y >= PAD + 8 * CELL) return;

                    int gx = (mp.X - PAD) / CELL;
                    int gy = (mp.Y - PAD) / CELL;

                    var allMoves = board.GetAllValidMoves(currentTurn);
                    bool mustCapture = allMoves.Exists(m => m.IsCapture);

                    if (selectedX != -1)
                    {
                        var move = validMoves.Find(m => m.ToX == gx && m.ToY == gy);
                        if (move != null)
                        {
                            board.ApplyMove(move);
                            movesMade++;
                            if (move.IsCapture) piecesCaptured++;

                            var nextMoves = board.GetValidMoves(move.ToX, move.ToY, currentTurn);
                            bool canContinueCapture = move.IsCapture && nextMoves.Exists(m => m.IsCapture);

                            if (canContinueCapture)
                            {
                                selectedX = move.ToX;
                                selectedY = move.ToY;
                                validMoves = nextMoves.FindAll(m => m.IsCapture);
                            }
                            else
                            {
                                selectedX = selectedY = -1;
                                validMoves.Clear();
                                currentTurn = 3 - currentTurn;
                                gameOver = board.CheckGameOver(currentTurn);
                            }
                            return;
                        }
                    }

                    if (Board.ColorOf(board.Cells[gy, gx]) == currentTurn)
                    {
                        if (mustCapture)
                        {
                            var captureMoves = allMoves.FindAll(m => m.IsCapture && m.FromX == gx && m.FromY == gy);
                            if (captureMoves.Count > 0)
                            {
                                selectedX = gx; selectedY = gy;
                                validMoves = captureMoves;
                            }
                            else { selectedX = selectedY = -1; validMoves.Clear(); }
                        }
                        else
                        {
                            selectedX = gx; selectedY = gy;
                            validMoves = board.GetValidMoves(gx, gy, currentTurn);
                        }
                    }
                    else { selectedX = selectedY = -1; validMoves.Clear(); }
                }
                else if (gameState == GameState.Paused)
                {
                    if (mousePos.X >= 300 && mousePos.X <= 600 && mousePos.Y >= 350 && mousePos.Y <= 410)
                        gameState = GameState.Playing;
                    else if (mousePos.X >= 300 && mousePos.X <= 600 && mousePos.Y >= 430 && mousePos.Y <= 490)
                    {
                        movesMade = 0; piecesCaptured = 0;
                        board.SetupBoard(); currentTurn = 1; gameOver = -1;
                        botThinking = false; isAnimating = false;
                        selectedX = selectedY = -1; validMoves.Clear();
                        timer.Restart();
                        gameState = GameState.Playing;
                    }
                    else if (mousePos.X >= 300 && mousePos.X <= 600 && mousePos.Y >= 510 && mousePos.Y <= 570)
                    {
                        isAnimating = false; botThinking = false;
                        selectedX = selectedY = -1; validMoves.Clear();
                        gameState = GameState.Menu;
                    }
                }
                else if (gameState == GameState.GameOver)
                {
                    if (mousePos.X >= 300 && mousePos.X <= 440 && mousePos.Y >= 500 && mousePos.Y <= 560)
                        gameState = GameState.Menu;
                    else if (mousePos.X >= 460 && mousePos.X <= 600 && mousePos.Y >= 500 && mousePos.Y <= 560)
                    {
                        movesMade = 0; piecesCaptured = 0;
                        board.SetupBoard(); currentTurn = 1; gameOver = -1;
                        botThinking = false; isAnimating = false;
                        selectedX = selectedY = -1; validMoves.Clear();
                        timer.Restart();
                        gameState = GameState.Playing;
                    }
                }
            };

            window.KeyPressed += (s, e) =>
            {
                if (gameState == GameState.Settings && inputMode > 0)
                {
                    if (e.Code == Keyboard.Key.BackSpace && currentInput.Length > 0)
                        currentInput = currentInput.Substring(0, currentInput.Length - 1);
                    else if (e.Code == Keyboard.Key.Escape)
                    {
                        inputMode = 0;
                        gameState = GameState.Menu;
                    }
                }
                else if (e.Code == Keyboard.Key.Escape)
                {
                    if (gameState == GameState.Playing) gameState = GameState.Paused;
                    else if (gameState == GameState.Paused) gameState = GameState.Playing;
                    else if (gameState == GameState.Difficulty || gameState == GameState.Settings ||
                             gameState == GameState.About || gameState == GameState.ExitConfirm ||
                             gameState == GameState.Stats || gameState == GameState.ModeSelect)  // ← добавлено ModeSelect
                        gameState = GameState.Menu;
                }
            };

            while (window.IsOpen)
            {
                window.DispatchEvents();

                switch (gameState)
                {
                    case GameState.Menu: DrawMenu(window, font); break;
                    case GameState.ModeSelect: DrawModeSelectScreen(window, font); break;  // ← новое
                    case GameState.Difficulty: DrawDifficultyScreen(window, font); break;
                    case GameState.Settings: DrawSettingsScreen(window, font); break;
                    case GameState.About: DrawAboutScreen(window, font); break;
                    case GameState.ExitConfirm: DrawExitConfirm(window, font); break;
                    case GameState.Stats: DrawStatsScreen(window, font); break;
                    case GameState.Playing:
                        UpdateGame(board, ref currentTurn, ref gameOver, ref gameState);
                        DrawGame(window, board, font, selectedX, selectedY, validMoves, currentTurn, timer, gameOver);
                        break;
                    case GameState.Paused: DrawPauseOverlay(window, font); break;
                    case GameState.GameOver: DrawGameOver(window, font, gameOver); break;
                }
            }
        }

        // ← новое: отрисовка экрана ModeSelect
        private static void DrawModeSelectScreen(RenderWindow window, Font font)
        {
            window.Clear(new Color(30, 30, 30));
            var title = new Text("Выбор режима", font, 48);
            title.Position = new Vector2f(300, 150);
            title.FillColor = new Color(255, 200, 50);
            window.Draw(title);
            foreach (var button in modeButtons) button.Draw(window);
            window.Display();
        }

        private static void LoadTheme()
        {
            try
            {
                if (File.Exists("theme.txt"))
                {
                    string themeStr = File.ReadAllText("theme.txt").Trim();
                    if (themeStr == "Dark") currentTheme = Theme.Dark;
                    else currentTheme = Theme.Light;
                }
            }
            catch { currentTheme = Theme.Light; }
            ApplyTheme();
        }

        private static void SaveTheme()
        {
            try { File.WriteAllText("theme.txt", currentTheme.ToString()); }
            catch { }
        }

        private static void ApplyTheme()
        {
            if (currentTheme == Theme.Light)
            {
                boardLightColor = new Color(240, 217, 181); boardDarkColor = new Color(60, 40, 20);
                backgroundColor = new Color(119, 149, 86); frameColor = new Color(101, 67, 33);
                borderColor = new Color(212, 175, 55); textColor = new Color(240, 217, 181);
            }
            else
            {
                boardLightColor = new Color(180, 180, 180); boardDarkColor = new Color(40, 40, 40);
                backgroundColor = new Color(30, 30, 30); frameColor = new Color(20, 20, 20);
                borderColor = new Color(100, 100, 100); textColor = new Color(200, 200, 200);
            }
        }

        private static void UpdateGame(Board board, ref int currentTurn, ref int gameOver, ref GameState gameState)
        {
            if (isAnimating)
            {
                animProgress += animTimer.ElapsedMilliseconds;
                if (animProgress >= ANIM_DURATION) { isAnimating = false; animProgress = ANIM_DURATION; }
                animTimer.Restart();
                return;
            }

            if (currentTurn == BOT_PLAYER && gameOver == -1)
            {
                if (!botThinking)
                {
                    var botMove = Bot.GetMove(board, BOT_PLAYER, botDifficulty);
                    if (botMove != null)
                    {
                        animFromX = PAD + botMove.FromX * CELL + CELL / 2;
                        animFromY = PAD + botMove.FromY * CELL + CELL / 2;
                        animToX = PAD + botMove.ToX * CELL + CELL / 2;
                        animToY = PAD + botMove.ToY * CELL + CELL / 2;
                        animPieceValue = board.Cells[botMove.FromY, botMove.FromX];
                        animProgress = 0; isAnimating = true; animTimer.Restart();

                        board.ApplyMove(botMove);
                        botThinking = true; botDelay.Restart();
                    }
                    else { gameOver = 1; }
                }
                else
                {
                    if (botDelay.ElapsedMilliseconds >= 2000)
                    {
                        botThinking = false;
                        currentTurn = 1;
                        gameOver = board.CheckGameOver(currentTurn);
                    }
                }
            }

            if (gameOver != -1)
            {
                if (gameState == GameState.Playing)
                {
                    SaveEncryptedResult(gameOver);
                }
                gameState = GameState.GameOver;
            }
        }

        // --- AES-256-CBC шифрование ---
        private static byte[] EncryptAes(byte[] data)
        {
            using (Aes aes = Aes.Create())
            {
                aes.Key = AES_KEY;
                aes.IV = AES_IV;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;

                using (var encryptor = aes.CreateEncryptor())
                {
                    return encryptor.TransformFinalBlock(data, 0, data.Length);
                }
            }
        }

        private static byte[] DecryptAes(byte[] data)
        {
            using (Aes aes = Aes.Create())
            {
                aes.Key = AES_KEY;
                aes.IV = AES_IV;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;

                using (var decryptor = aes.CreateDecryptor())
                {
                    return decryptor.TransformFinalBlock(data, 0, data.Length);
                }
            }
        }

        private static void SaveEncryptedResult(int gameOver)
        {
            try
            {
                string filePath = "scores.dat";

                // Читаем старые записи (расшифровываем весь файл как один блок)
                string allText = "";
                if (File.Exists(filePath))
                {
                    byte[] oldData = File.ReadAllBytes(filePath);
                    if (oldData.Length > 0)
                        allText = Encoding.UTF8.GetString(DecryptAes(oldData));
                }

                // Добавляем новую строку
                string newLine = $"{playerName}|{gameOver}|{movesMade}|{piecesCaptured}|{DateTime.Now:yyyy-MM-dd HH:mm}\n";
                allText += newLine;

                // Шифруем весь текст обратно и записываем
                byte[] encrypted = EncryptAes(Encoding.UTF8.GetBytes(allText));
                File.WriteAllBytes(filePath, encrypted);
            }
            catch { }
        }

        private class GameRecord
        {
            public string Name;
            public int Result;
            public int Moves;
            public int Captures;
        }

        private static List<GameRecord> LoadEncryptedResults()
        {
            var records = new List<GameRecord>();
            try
            {
                if (File.Exists("scores.dat"))
                {
                    byte[] data = File.ReadAllBytes("scores.dat");
                    if (data.Length > 0)
                    {
                        byte[] decrypted = DecryptAes(data);
                        string text = Encoding.UTF8.GetString(decrypted);
                        foreach (var line in text.Split('\n'))
                        {
                            if (string.IsNullOrWhiteSpace(line)) continue;
                            var parts = line.Split('|');
                            if (parts.Length >= 4)
                            {
                                records.Add(new GameRecord
                                {
                                    Name = parts[0],
                                    Result = int.Parse(parts[1]),
                                    Moves = int.Parse(parts[2]),
                                    Captures = int.Parse(parts[3])
                                });
                            }
                        }
                    }
                }
            }
            catch { }
            return records;
        }

        private static void DrawMenu(RenderWindow window, Font font)
        {
            window.Clear(new Color(30, 30, 30));
            var title = new Text("CHECKERS GAME", font, 56);
            title.Position = new Vector2f(250, 100);
            title.FillColor = new Color(255, 200, 50);
            window.Draw(title);

            var subtitle = new Text("Одиночная игра", font, 24);
            subtitle.Position = new Vector2f(330, 170);
            subtitle.FillColor = new Color(180, 180, 180);
            window.Draw(subtitle);

            foreach (var button in menuButtons) button.Draw(window);
            window.Display();
        }

        private static void DrawDifficultyScreen(RenderWindow window, Font font)
        {
            window.Clear(new Color(30, 30, 30));
            var title = new Text("Выбор сложности", font, 48);
            title.Position = new Vector2f(260, 150);
            title.FillColor = new Color(255, 200, 50);
            window.Draw(title);

            var current = new Text($"Текущая: {botDifficulty}", font, 24);
            current.Position = new Vector2f(330, 220);
            current.FillColor = Color.White;
            window.Draw(current);

            foreach (var button in difficultyButtons) button.Draw(window);
            window.Display();
        }

        // ← изменено: отрисовка экрана Settings с поддержкой двух имён
        private static void DrawSettingsScreen(RenderWindow window, Font font)
        {
            window.Clear(new Color(30, 30, 30));
            var title = new Text("Настройки", font, 48);
            title.Position = new Vector2f(330, 100);
            title.FillColor = new Color(255, 200, 50);
            window.Draw(title);

            // Имя первого игрока
            var nameLabel = new Text("Имя игрока 1:", font, 28);
            nameLabel.Position = new Vector2f(250, 180);
            nameLabel.FillColor = Color.White;
            window.Draw(nameLabel);

            var nameInput1 = new RectangleShape(new Vector2f(400, 50));
            nameInput1.Position = new Vector2f(250, 220);
            nameInput1.FillColor = new Color(50, 50, 50);
            nameInput1.OutlineColor = inputMode == 1 ? Color.Yellow : new Color(100, 100, 100);
            nameInput1.OutlineThickness = 2;
            window.Draw(nameInput1);

            var nameText1 = new Text(inputMode == 1 ? currentInput : playerName, font, 24);
            nameText1.Position = new Vector2f(260, 230);
            nameText1.FillColor = Color.White;
            window.Draw(nameText1);

            // Имя второго игрока (только для режима 2 игрока)
            if (isTwoPlayer)
            {
                var nameLabel2 = new Text("Имя игрока 2:", font, 28);
                nameLabel2.Position = new Vector2f(250, 300);
                nameLabel2.FillColor = Color.White;
                window.Draw(nameLabel2);

                var nameInput2 = new RectangleShape(new Vector2f(400, 50));
                nameInput2.Position = new Vector2f(250, 340);
                nameInput2.FillColor = new Color(50, 50, 50);
                nameInput2.OutlineColor = inputMode == 2 ? Color.Yellow : new Color(100, 100, 100);
                nameInput2.OutlineThickness = 2;
                window.Draw(nameInput2);

                var nameText2 = new Text(inputMode == 2 ? currentInput : player2Name, font, 24);
                nameText2.Position = new Vector2f(260, 350);
                nameText2.FillColor = Color.White;
                window.Draw(nameText2);
            }

            // Тема
            float themeY = isTwoPlayer ? 420 : 300;
            var themeLabel = new Text($"Оформление: {(currentTheme == Theme.Light ? "Светлое" : "Тёмное")}", font, 28);
            themeLabel.Position = new Vector2f(250, themeY);
            themeLabel.FillColor = Color.White;
            window.Draw(themeLabel);

            var themeBtn = new RectangleShape(new Vector2f(300, 60));
            themeBtn.Position = new Vector2f(300, themeY + 20);
            themeBtn.FillColor = new Color(60, 60, 60);
            themeBtn.OutlineColor = new Color(200, 200, 200);
            themeBtn.OutlineThickness = 2;
            window.Draw(themeBtn);
            var themeBtnText = new Text("Сменить тему", font, 24);
            themeBtnText.Position = new Vector2f(330, themeY + 35);
            themeBtnText.FillColor = Color.White;
            window.Draw(themeBtnText);

            // Кнопка Сохранить
            float saveY = themeY + 100;
            var saveBtn = new RectangleShape(new Vector2f(300, 60));
            saveBtn.Position = new Vector2f(300, saveY);
            saveBtn.FillColor = new Color(60, 60, 60);
            saveBtn.OutlineColor = new Color(200, 200, 200);
            saveBtn.OutlineThickness = 2;
            window.Draw(saveBtn);
            var saveText = new Text("Сохранить", font, 28);
            saveText.Position = new Vector2f(350, saveY + 15);
            saveText.FillColor = Color.White;
            window.Draw(saveText);

            var hint = new Text("Кликни на поле - введи имя, Esc - отмена", font, 20);
            hint.Position = new Vector2f(250, saveY + 80);
            hint.FillColor = new Color(180, 180, 180);
            window.Draw(hint);

            window.Display();
        }

        private static void DrawAboutScreen(RenderWindow window, Font font)
        {
            window.Clear(new Color(30, 30, 30));
            var title = new Text("О создателях", font, 48);
            title.Position = new Vector2f(300, 200);
            title.FillColor = new Color(255, 200, 50);
            window.Draw(title);

            var p1 = new Text("Руководитель: 2025-4-05-zah", font, 32);
            p1.Position = new Vector2f(250, 300);
            p1.FillColor = Color.White;
            window.Draw(p1);

            var p2 = new Text("Разработчик: 2025-4-03-gol", font, 32);
            p2.Position = new Vector2f(250, 360);
            p2.FillColor = Color.White;
            window.Draw(p2);

            var backBtn = new RectangleShape(new Vector2f(300, 60));
            backBtn.Position = new Vector2f(300, 600);
            backBtn.FillColor = new Color(60, 60, 60);
            backBtn.OutlineColor = new Color(200, 200, 200);
            backBtn.OutlineThickness = 2;
            window.Draw(backBtn);
            var backText = new Text("Назад", font, 28);
            backText.Position = new Vector2f(380, 615);
            backText.FillColor = Color.White;
            window.Draw(backText);

            window.Display();
        }

        private static void DrawExitConfirm(RenderWindow window, Font font)
        {
            var overlay = new RectangleShape(new Vector2f(900, 900));
            overlay.FillColor = new Color(0, 0, 0, 200);
            window.Draw(overlay);

            var text = new Text("Хотите выйти из игры?", font, 40);
            text.Position = new Vector2f(230, 350);
            text.FillColor = Color.White;
            window.Draw(text);

            var yesBtn = new RectangleShape(new Vector2f(140, 60));
            yesBtn.Position = new Vector2f(300, 450);
            yesBtn.FillColor = new Color(60, 60, 60);
            yesBtn.OutlineColor = new Color(200, 200, 200);
            yesBtn.OutlineThickness = 2;
            window.Draw(yesBtn);
            var yesText = new Text("Да", font, 28);
            yesText.Position = new Vector2f(345, 465);
            yesText.FillColor = Color.White;
            window.Draw(yesText);

            var noBtn = new RectangleShape(new Vector2f(140, 60));
            noBtn.Position = new Vector2f(460, 450);
            noBtn.FillColor = new Color(60, 60, 60);
            noBtn.OutlineColor = new Color(200, 200, 200);
            noBtn.OutlineThickness = 2;
            window.Draw(noBtn);
            var noText = new Text("Нет", font, 28);
            noText.Position = new Vector2f(500, 465);
            noText.FillColor = Color.White;
            window.Draw(noText);

            window.Display();
        }

        private static void DrawStatsScreen(RenderWindow window, Font font)
        {
            window.Clear(new Color(30, 30, 30));
            var title = new Text("СТАТИСТИКА", font, 52);
            title.Position = new Vector2f(280, 120);
            title.FillColor = new Color(255, 200, 50);
            window.Draw(title);

            var records = LoadEncryptedResults();

            if (records.Count == 0)
            {
                var empty = new Text("Пока нет сыгранных партий", font, 28);
                empty.Position = new Vector2f(260, 300);
                empty.FillColor = new Color(180, 180, 180);
                window.Draw(empty);
            }
            else
            {
                float colName = 150, colRes = 400, colMoves = 550, colCap = 700;
                var hName = new Text("Игрок", font, 24); hName.Position = new Vector2f(colName, 220); hName.FillColor = Color.White; window.Draw(hName);
                var hRes = new Text("Результат", font, 24); hRes.Position = new Vector2f(colRes, 220); hRes.FillColor = Color.White; window.Draw(hRes);
                var hMoves = new Text("Ходы", font, 24); hMoves.Position = new Vector2f(colMoves, 220); hMoves.FillColor = Color.White; window.Draw(hMoves);
                var hCap = new Text("Взятия", font, 24); hCap.Position = new Vector2f(colCap, 220); hCap.FillColor = Color.White; window.Draw(hCap);

                float y = 260;
                foreach (var rec in records)
                {
                    var rName = new Text(rec.Name, font, 22); rName.Position = new Vector2f(colName, y); rName.FillColor = Color.White; window.Draw(rName);
                    var rRes = new Text(rec.Result == 1 ? "Победа" : "Поражение", font, 22);
                    rRes.Position = new Vector2f(colRes, y); rRes.FillColor = rec.Result == 1 ? new Color(100, 255, 100) : new Color(255, 100, 100); window.Draw(rRes);
                    var rMoves = new Text(rec.Moves.ToString(), font, 22); rMoves.Position = new Vector2f(colMoves, y); rMoves.FillColor = Color.White; window.Draw(rMoves);
                    var rCap = new Text(rec.Captures.ToString(), font, 22); rCap.Position = new Vector2f(colCap, y); rCap.FillColor = Color.White; window.Draw(rCap);
                    y += 40;
                }
            }

            var backBtn = new RectangleShape(new Vector2f(300, 60));
            backBtn.Position = new Vector2f(300, 700);
            backBtn.FillColor = new Color(60, 60, 60);
            backBtn.OutlineColor = new Color(200, 200, 200);
            backBtn.OutlineThickness = 2;
            window.Draw(backBtn);
            var backText = new Text("Назад", font, 28);
            backText.Position = new Vector2f(380, 715);
            backText.FillColor = Color.White;
            window.Draw(backText);

            window.Display();
        }

        private static void DrawGame(RenderWindow window, Board board, Font font,
                                      int selectedX, int selectedY, List<Move> validMoves,
                                      int currentTurn, Stopwatch timer, int gameOver)
        {
            window.Clear(backgroundColor);
            var frame = new RectangleShape(new Vector2f(900, 900));
            frame.FillColor = frameColor;
            window.Draw(frame);

            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                {
                    var sq = new RectangleShape(new Vector2f(CELL, CELL));
                    sq.Position = new Vector2f(PAD + x * CELL, PAD + y * CELL);
                    sq.FillColor = ((x + y) % 2 == 0) ? boardLightColor : boardDarkColor;
                    window.Draw(sq);
                }

            var border = new RectangleShape(new Vector2f(8 * CELL, 8 * CELL));
            border.Position = new Vector2f(PAD, PAD);
            border.FillColor = Color.Transparent;
            border.OutlineColor = borderColor;
            border.OutlineThickness = 3;
            window.Draw(border);

            for (int x = 0; x < 8; x++)
            {
                var letter = new Text(((char)('a' + x)).ToString(), font, 20);
                letter.Position = new Vector2f(PAD + x * CELL + CELL / 2 - letter.GetLocalBounds().Width / 2, PAD + 8 * CELL + 8);
                letter.FillColor = textColor;
                window.Draw(letter);
            }
            for (int y = 0; y < 8; y++)
            {
                var num = new Text((8 - y).ToString(), font, 20);
                num.Position = new Vector2f(PAD - 28, PAD + y * CELL + CELL / 2 - 12);
                num.FillColor = textColor;
                window.Draw(num);
            }

            var allMoves = board.GetAllValidMoves(currentTurn);
            bool mustCapture = allMoves.Exists(m => m.IsCapture);
            if (mustCapture)
            {
                var captureCells = allMoves.Where(m => m.IsCapture).Select(m => (m.FromX, m.FromY)).Distinct();
                foreach (var (fx, fy) in captureCells)
                {
                    var hl = new RectangleShape(new Vector2f(CELL, CELL));
                    hl.Position = new Vector2f(PAD + fx * CELL, PAD + fy * CELL);
                    hl.FillColor = Color.Transparent;
                    hl.OutlineColor = new Color(255, 120, 0);
                    hl.OutlineThickness = 4;
                    window.Draw(hl);
                }
            }

            if (selectedX != -1)
            {
                var hl = new RectangleShape(new Vector2f(CELL, CELL));
                hl.Position = new Vector2f(PAD + selectedX * CELL, PAD + selectedY * CELL);
                hl.FillColor = Color.Transparent;
                hl.OutlineColor = Color.Yellow;
                hl.OutlineThickness = 4;
                window.Draw(hl);
                foreach (var m in validMoves)
                {
                    var dot = new CircleShape(15);
                    dot.FillColor = m.IsCapture ? new Color(255, 80, 80, 200) : new Color(0, 255, 0, 150);
                    dot.Position = new Vector2f(PAD + m.ToX * CELL + 35, PAD + m.ToY * CELL + 35);
                    window.Draw(dot);
                }
            }

            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                {
                    int v = board.Cells[y, x];
                    if (v == Board.EMPTY) continue;
                    float pieceRadius = CELL * 0.4f;

                    var shadow = new CircleShape(pieceRadius);
                    shadow.Position = new Vector2f(PAD + x * CELL + (CELL - pieceRadius * 2) / 2 + 4, PAD + y * CELL + (CELL - pieceRadius * 2) / 2 + 6);
                    shadow.FillColor = new Color(0, 0, 0, 70);
                    window.Draw(shadow);

                    var piece = new CircleShape(pieceRadius);
                    piece.Position = new Vector2f(PAD + x * CELL + (CELL - pieceRadius * 2) / 2, PAD + y * CELL + (CELL - pieceRadius * 2) / 2);
                    piece.FillColor = Board.ColorOf(v) == 1 ? Color.Black : new Color(200, 0, 0);
                    piece.OutlineColor = Color.White;
                    piece.OutlineThickness = 2;
                    window.Draw(piece);

                    if (Board.IsKing(v))
                    {
                        DrawCrown(window, piece.Position.X + pieceRadius, piece.Position.Y + pieceRadius, CELL * 0.16f, new Color(255, 215, 0));
                    }
                }

            if (isAnimating)
            {
                float t = animProgress / ANIM_DURATION;
                float currentX = animFromX + (animToX - animFromX) * t;
                float currentY = animFromY + (animToY - animFromY) * t;
                float pieceRadius = CELL * 0.4f;

                var shadow = new CircleShape(pieceRadius);
                shadow.Position = new Vector2f(currentX - pieceRadius + 4, currentY - pieceRadius + 6);
                shadow.FillColor = new Color(0, 0, 0, 70);
                window.Draw(shadow);

                var piece = new CircleShape(pieceRadius);
                piece.Position = new Vector2f(currentX - pieceRadius, currentY - pieceRadius);
                piece.FillColor = Board.ColorOf(animPieceValue) == 1 ? Color.Black : new Color(200, 0, 0);
                piece.OutlineColor = Color.White;
                piece.OutlineThickness = 2;
                window.Draw(piece);
            }

            string turnInfo = currentTurn == 1 ? $"Ход: {playerName}" : "Ход: Бот";
            var nameText = new Text(turnInfo, font, 22);
            nameText.Position = new Vector2f(10, 10);
            nameText.FillColor = currentTurn == 1 ? Color.White : new Color(255, 180, 180);
            window.Draw(nameText);

            var timeText = new Text(FormatTime(timer.Elapsed), font, 22);
            timeText.Position = new Vector2f(700, 10);
            timeText.FillColor = Color.White;
            window.Draw(timeText);

            int blackCount = board.CountPieces(1);
            int redCount = board.CountPieces(2);
            string blackStr = $"Чёрные: {blackCount}";
            string redStr = $"Красные: {redCount}";
            var bText = new Text(blackStr, font, 22);
            var rText = new Text(redStr, font, 22);
            float gap = 30;
            float totalW = bText.GetLocalBounds().Width + gap + rText.GetLocalBounds().Width;
            float startX = (900 - totalW) / 2;
            bText.Position = new Vector2f(startX, 25); bText.FillColor = Color.White; window.Draw(bText);
            rText.Position = new Vector2f(startX + bText.GetLocalBounds().Width + gap, 25); rText.FillColor = new Color(220, 60, 60); window.Draw(rText);

            var exitBtn = new RectangleShape(new Vector2f(90, 34));
            exitBtn.Position = new Vector2f(800, 8);
            exitBtn.FillColor = new Color(60, 60, 60);
            exitBtn.OutlineColor = new Color(200, 200, 200);
            exitBtn.OutlineThickness = 1;
            window.Draw(exitBtn);
            var exitText = new Text("Выйти", font, 20);
            exitText.Position = new Vector2f(816, 12);
            exitText.FillColor = Color.White;
            window.Draw(exitText);

            window.Display();
        }

        private static void DrawCrown(RenderWindow window, float cx, float cy, float s, Color color)
        {
            float baseW = s * 1.6f; float baseH = s * 0.4f; float baseX = cx - baseW / 2; float baseY = cy + s * 0.2f;
            var rect = new RectangleShape(new Vector2f(baseW, baseH));
            rect.Position = new Vector2f(baseX, baseY); rect.FillColor = color; rect.OutlineColor = new Color(120, 80, 0); rect.OutlineThickness = 1;
            window.Draw(rect);
            float toothW = baseW / 3; float toothH = s * 0.9f;
            for (int i = 0; i < 3; i++)
            {
                float tx = baseX + i * toothW;
                var tooth = new ConvexShape(3);
                tooth.SetPoint(0, new Vector2f(tx, baseY)); tooth.SetPoint(1, new Vector2f(tx + toothW, baseY)); tooth.SetPoint(2, new Vector2f(tx + toothW / 2, baseY - toothH));
                tooth.FillColor = color; tooth.OutlineColor = new Color(120, 80, 0); tooth.OutlineThickness = 1;
                window.Draw(tooth);
            }
        }

        private static void DrawPauseOverlay(RenderWindow window, Font font)
        {
            var overlay = new RectangleShape(new Vector2f(900, 900));
            overlay.FillColor = new Color(0, 0, 0, 180);
            window.Draw(overlay);
            var pauseText = new Text("ПАУЗА", font, 72);
            pauseText.Position = new Vector2f(320, 250);
            pauseText.FillColor = Color.White;
            window.Draw(pauseText);

            var btn1 = new RectangleShape(new Vector2f(300, 60)); btn1.Position = new Vector2f(300, 350); btn1.FillColor = new Color(60, 60, 60); btn1.OutlineColor = new Color(200, 200, 200); btn1.OutlineThickness = 2; window.Draw(btn1);
            var txt1 = new Text("Возобновить", font, 28); txt1.Position = new Vector2f(330, 365); txt1.FillColor = Color.White; window.Draw(txt1);

            var btn2 = new RectangleShape(new Vector2f(300, 60)); btn2.Position = new Vector2f(300, 430); btn2.FillColor = new Color(60, 60, 60); btn2.OutlineColor = new Color(200, 200, 200); btn2.OutlineThickness = 2; window.Draw(btn2);
            var txt2 = new Text("Рестарт", font, 28); txt2.Position = new Vector2f(360, 445); txt2.FillColor = Color.White; window.Draw(txt2);

            var btn3 = new RectangleShape(new Vector2f(300, 60)); btn3.Position = new Vector2f(300, 510); btn3.FillColor = new Color(60, 60, 60); btn3.OutlineColor = new Color(200, 200, 200); btn3.OutlineThickness = 2; window.Draw(btn3);
            var txt3 = new Text("Выйти в меню", font, 28); txt3.Position = new Vector2f(330, 525); txt3.FillColor = Color.White; window.Draw(txt3);

            window.Display();
        }

        private static void DrawGameOver(RenderWindow window, Font font, int gameOver)
        {
            var overlay = new RectangleShape(new Vector2f(900, 900));
            overlay.FillColor = new Color(0, 0, 0, 200);
            window.Draw(overlay);

            string resultText = gameOver == 1 ? "ПОБЕДА!" : "ПОРАЖЕНИЕ";
            var goText = new Text(resultText, font, 64);
            goText.Position = new Vector2f(300, 250);
            goText.FillColor = gameOver == 1 ? new Color(100, 255, 100) : new Color(255, 100, 100);
            window.Draw(goText);

            var statsText = new Text($"Ходов: {movesMade}  |  Взятий: {piecesCaptured}", font, 32);
            statsText.Position = new Vector2f(250, 350);
            statsText.FillColor = Color.White;
            window.Draw(statsText);

            var btn1 = new RectangleShape(new Vector2f(140, 60)); btn1.Position = new Vector2f(300, 500); btn1.FillColor = new Color(60, 60, 60); btn1.OutlineColor = new Color(200, 200, 200); btn1.OutlineThickness = 2; window.Draw(btn1);
            var txt1 = new Text("Выход", font, 28); txt1.Position = new Vector2f(320, 515); txt1.FillColor = Color.White; window.Draw(txt1);

            var btn2 = new RectangleShape(new Vector2f(140, 60)); btn2.Position = new Vector2f(460, 500); btn2.FillColor = new Color(60, 60, 60); btn2.OutlineColor = new Color(200, 200, 200); btn2.OutlineThickness = 2; window.Draw(btn2);
            var txt2 = new Text("Рестарт", font, 28); txt2.Position = new Vector2f(480, 515); txt2.FillColor = Color.White; window.Draw(txt2);

            window.Display();
        }

        private static string FormatTime(TimeSpan t) => $"{(int)t.TotalMinutes:00}:{t.Seconds:00}";
    }
}