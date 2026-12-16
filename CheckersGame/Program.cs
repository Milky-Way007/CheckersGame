using SFML.Graphics;
using SFML.Window;
using SFML.System;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace CheckersGame
{
    public enum GameState
    {
        Menu,
        Setup,
        BotSetup,
        Playing,
        Paused,
        GameOver,
        Rating
    }

 

    // Темы оформления
    public enum Theme
    {
        Light,  // Светлая (классическая)
        Dark    // Тёмная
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

        static List<MenuButton> menuButtons = new List<MenuButton>();
        static List<MenuButton> botDifficultyButtons = new List<MenuButton>();

        static string player1Name = "Игрок 1";
        static string player2Name = "Игрок 2";
        static string currentInput = "";
        static int inputMode = 0;
        static bool isPvP = false;

        static bool botThinking = false;
        static Stopwatch botDelay = new Stopwatch();

        static Rating rating = new Rating();
        static BotDifficulty botDifficulty = BotDifficulty.Medium;
        static Theme currentTheme = Theme.Light;

        // Цвета для тем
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

            var window = new RenderWindow(new VideoMode(900, 900), "English Checkers");
            window.Closed += (s, e) => window.Close();
            window.SetFramerateLimit(60);

            window.SetView(new View(new FloatRect(0, 0, 900, 900)));
            window.Resized += (s, e) =>
            {
                var view = new View(new FloatRect(0, 0, 900, 900));
                window.SetView(view);
            };

            Font font = new Font("assets/Roboto-Regular.ttf");
            rating.Load();
            LoadTheme(); // Загружаем тему из файла

            int currentTurn = 1;
            int selectedX = -1, selectedY = -1;
            var validMoves = new List<Move>();
            int gameOver = -1;
            var timer = new Stopwatch();
            timer.Start();

            GameState gameState = GameState.Menu;

            menuButtons.Clear();
            menuButtons.Add(new MenuButton(300, 280, 300, 60, "Играть против бота", "play_bot", font));
            menuButtons.Add(new MenuButton(300, 360, 300, 60, "Играть вдвоём", "play_pvp", font));
            menuButtons.Add(new MenuButton(300, 440, 300, 60, "Рейтинг", "rating", font));
            menuButtons.Add(new MenuButton(300, 520, 300, 60, "Сменить тему", "change_theme", font));
            menuButtons.Add(new MenuButton(300, 600, 300, 60, "Выход", "exit", font));

            botDifficultyButtons.Clear();
            botDifficultyButtons.Add(new MenuButton(300, 320, 300, 60, "Новичок", "bot_easy", font));
            botDifficultyButtons.Add(new MenuButton(300, 400, 300, 60, "Средний", "bot_medium", font));
            botDifficultyButtons.Add(new MenuButton(300, 480, 300, 60, "Продвинутый", "bot_hard", font));
            botDifficultyButtons.Add(new MenuButton(300, 560, 300, 60, "Назад", "bot_back", font));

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
                            if (button.Action == "play_bot")
                            {
                                gameState = GameState.BotSetup;
                            }
                            else if (button.Action == "play_pvp")
                            {
                                isPvP = true;
                                inputMode = 1;
                                currentInput = "";
                                gameState = GameState.Setup;
                            }
                            else if (button.Action == "rating")
                            {
                                gameState = GameState.Rating;
                            }
                            else if (button.Action == "change_theme")
                            {
                                currentTheme = (currentTheme == Theme.Light) ? Theme.Dark : Theme.Light;
                                ApplyTheme();
                                SaveTheme();
                            }
                            else if (button.Action == "exit")
                            {
                                window.Close();
                            }
                            break;
                        }
                    }
                }
                else if (gameState == GameState.BotSetup)
                {
                    foreach (var button in botDifficultyButtons)
                    {
                        if (button.IsHovered(mousePos))
                        {
                            if (button.Action == "bot_back")
                            {
                                gameState = GameState.Menu;
                                break;
                            }

                            if (button.Action == "bot_easy")
                                botDifficulty = BotDifficulty.Easy;
                            else if (button.Action == "bot_medium")
                                botDifficulty = BotDifficulty.Medium;
                            else if (button.Action == "bot_hard")
                                botDifficulty = BotDifficulty.Hard;

                            isPvP = false;
                            player2Name = "Бот";
                            board.SetupBoard();
                            currentTurn = 1;
                            selectedX = selectedY = -1;
                            validMoves.Clear();
                            gameOver = -1;
                            botThinking = false;
                            timer.Restart();
                            gameState = GameState.Playing;
                            break;
                        }
                    }
                }
                else if (gameState == GameState.Setup)
                {
                    if (mousePos.X >= 300 && mousePos.X <= 600 &&
                        mousePos.Y >= 500 && mousePos.Y <= 560)
                    {
                        board.SetupBoard();
                        currentTurn = 1;
                        gameOver = -1;
                        botThinking = false;
                        timer.Restart();
                        gameState = GameState.Playing;
                    }
                }
                else if (gameState == GameState.Playing)
                {
                    if (gameOver != -1) return;
                    if (!isPvP && (currentTurn != 1 || botThinking)) return;

                    if (mp.X < PAD || mp.X >= PAD + 8 * CELL ||
                        mp.Y < PAD || mp.Y >= PAD + 8 * CELL) return;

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
                            else
                            {
                                selectedX = selectedY = -1;
                                validMoves.Clear();
                            }
                        }
                        else
                        {
                            selectedX = gx; selectedY = gy;
                            validMoves = board.GetValidMoves(gx, gy, currentTurn);
                        }
                    }
                    else
                    {
                        selectedX = selectedY = -1;
                        validMoves.Clear();
                    }
                }
                else if (gameState == GameState.Paused)
                {
                    if (mousePos.X >= 300 && mousePos.X <= 600 &&
                        mousePos.Y >= 450 && mousePos.Y <= 510)
                    {
                        gameState = GameState.Playing;
                    }
                }
                else if (gameState == GameState.GameOver)
                {
                    if (mousePos.X >= 300 && mousePos.X <= 600 &&
                        mousePos.Y >= 500 && mousePos.Y <= 560)
                    {
                        gameState = GameState.Menu;
                    }
                }
                else if (gameState == GameState.Rating)
                {
                    if (mousePos.X >= 300 && mousePos.X <= 600 &&
                        mousePos.Y >= 700 && mousePos.Y <= 760)
                    {
                        gameState = GameState.Menu;
                    }
                }
            };

            window.KeyPressed += (s, e) =>
            {
                if (gameState == GameState.Setup && inputMode > 0)
                {
                    if (e.Code == Keyboard.Key.Return)
                    {
                        if (inputMode == 1)
                        {
                            player1Name = currentInput.Length > 0 ? currentInput : "Игрок 1";
                            inputMode = 2;
                            currentInput = "";
                        }
                        else if (inputMode == 2)
                        {
                            player2Name = currentInput.Length > 0 ? currentInput : "Игрок 2";
                            inputMode = 0;
                        }
                    }
                    else if (e.Code == Keyboard.Key.BackSpace)
                    {
                        if (currentInput.Length > 0)
                            currentInput = currentInput.Substring(0, currentInput.Length - 1);
                    }
                    else if (e.Code == Keyboard.Key.Escape)
                    {
                        inputMode = 0;
                        gameState = GameState.Menu;
                    }
                    else
                    {
                        char c = (char)e.Code;
                        if (char.IsLetterOrDigit(c) || c == ' ' || c == '_')
                        {
                            if (currentInput.Length < 20)
                                currentInput += c;
                        }
                    }
                }
                else if (e.Code == Keyboard.Key.Escape)
                {
                    if (gameState == GameState.Playing)
                        gameState = GameState.Paused;
                    else if (gameState == GameState.Paused)
                        gameState = GameState.Playing;
                    else if (gameState == GameState.BotSetup)
                        gameState = GameState.Menu;
                }
            };

            while (window.IsOpen)
            {
                window.DispatchEvents();

                switch (gameState)
                {
                    case GameState.Menu:
                        DrawMenu(window, font);
                        break;

                    case GameState.Setup:
                        DrawSetupScreen(window, font);
                        break;

                    case GameState.BotSetup:
                        DrawBotSetupScreen(window, font);
                        break;

                    case GameState.Playing:
                        UpdateGame(board, ref currentTurn, ref gameOver, ref gameState);
                        DrawGame(window, board, font, selectedX, selectedY, validMoves, currentTurn, timer, gameOver);
                        break;

                    case GameState.Paused:
                        DrawPauseOverlay(window, font);
                        break;

                    case GameState.GameOver:
                        DrawGameOver(window, font, gameOver);
                        break;

                    case GameState.Rating:
                        DrawRatingScreen(window, font);
                        break;
                }
            }
        }

        // Загрузка темы из файла
        private static void LoadTheme()
        {
            try
            {
                if (File.Exists("theme.txt"))
                {
                    string themeStr = File.ReadAllText("theme.txt").Trim();
                    if (themeStr == "Dark")
                        currentTheme = Theme.Dark;
                    else
                        currentTheme = Theme.Light;
                }
            }
            catch
            {
                currentTheme = Theme.Light;
            }
            ApplyTheme();
        }

        // Сохранение темы в файл
        private static void SaveTheme()
        {
            try
            {
                File.WriteAllText("theme.txt", currentTheme.ToString());
            }
            catch { }
        }

        // Применение темы
        private static void ApplyTheme()
        {
            if (currentTheme == Theme.Light)
            {
                boardLightColor = new Color(240, 217, 181);
                boardDarkColor = new Color(60, 40, 20);
                backgroundColor = new Color(119, 149, 86);
                frameColor = new Color(101, 67, 33);
                borderColor = new Color(212, 175, 55);
                textColor = new Color(240, 217, 181);
            }
            else
            {
                boardLightColor = new Color(180, 180, 180);
                boardDarkColor = new Color(40, 40, 40);
                backgroundColor = new Color(30, 30, 30);
                frameColor = new Color(20, 20, 20);
                borderColor = new Color(100, 100, 100);
                textColor = new Color(200, 200, 200);
            }
        }

        private static void UpdateGame(Board board, ref int currentTurn, ref int gameOver, ref GameState gameState)
        {
            if (!isPvP && currentTurn == BOT_PLAYER && gameOver == -1)
            {
                if (!botThinking)
                {
                    var botMove = Bot.GetMove(board, BOT_PLAYER, botDifficulty);
                    if (botMove != null)
                    {
                        board.ApplyMove(botMove);
                        botThinking = true;
                        botDelay.Restart();
                    }
                    else
                    {
                        gameOver = 1;
                    }
                }
                else
                {
                    if (botDelay.ElapsedMilliseconds >= 1500)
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
                    string winner = gameOver == 1 ? player1Name : player2Name;
                    string loser = gameOver == 1 ? player2Name : player1Name;
                    rating.RecordGame(winner, loser);
                }
                gameState = GameState.GameOver;
            }
        }

        private static void DrawMenu(RenderWindow window, Font font)
        {
            window.Clear(new Color(30, 30, 30));
            var title = new Text("CHECKERS GAME", font, 56);
            title.Position = new Vector2f(250, 100);
            title.FillColor = new Color(255, 200, 50);
            window.Draw(title);

            var themeText = new Text($"Тема: {(currentTheme == Theme.Light ? "Светлая" : "Тёмная")}", font, 22);
            themeText.Position = new Vector2f(320, 180);
            themeText.FillColor = new Color(180, 180, 180);
            window.Draw(themeText);

            var subtitle = new Text("Выбери режим игры", font, 28);
            subtitle.Position = new Vector2f(320, 220);
            subtitle.FillColor = new Color(200, 200, 200);
            window.Draw(subtitle);

            foreach (var button in menuButtons) button.Draw(window);
            window.Display();
        }

        private static void DrawBotSetupScreen(RenderWindow window, Font font)
        {
            window.Clear(new Color(30, 30, 30));

            var title = new Text("Уровень сложности", font, 48);
            title.Position = new Vector2f(240, 150);
            title.FillColor = new Color(255, 200, 50);
            window.Draw(title);

            var desc = new Text("Новичок - случайные ходы", font, 20);
            desc.Position = new Vector2f(250, 220);
            desc.FillColor = new Color(180, 180, 180);
            window.Draw(desc);

            var desc2 = new Text("Средний - эвристика ходов", font, 20);
            desc2.Position = new Vector2f(250, 250);
            desc2.FillColor = new Color(180, 180, 180);
            window.Draw(desc2);

            var desc3 = new Text("Продвинутый - просчёт на ход вперёд", font, 20);
            desc3.Position = new Vector2f(250, 280);
            desc3.FillColor = new Color(180, 180, 180);
            window.Draw(desc3);

            foreach (var button in botDifficultyButtons) button.Draw(window);
            window.Display();
        }

        private static void DrawRatingScreen(RenderWindow window, Font font)
        {
            window.Clear(new Color(30, 30, 30));

            var title = new Text("ТАБЛИЦА ЛИДЕРОВ", font, 52);
            title.Position = new Vector2f(230, 120);
            title.FillColor = new Color(255, 200, 50);
            window.Draw(title);

            var top = rating.GetTop(10);

            if (top.Count == 0)
            {
                var empty = new Text("Пока нет сыгранных партий", font, 28);
                empty.Position = new Vector2f(280, 300);
                empty.FillColor = new Color(180, 180, 180);
                window.Draw(empty);
            }
            else
            {
                var header = new Text("Игрок              Победы   Поражения", font, 26);
                header.Position = new Vector2f(220, 220);
                header.FillColor = Color.White;
                window.Draw(header);

                float y = 270;
                int rank = 1;
                foreach (var (name, wins, losses) in top)
                {
                    var row = new Text($"{rank}. {name,-18} {wins,-8} {losses}", font, 24);
                    row.Position = new Vector2f(220, y);
                    row.FillColor = rank == 1 ? new Color(255, 215, 0) : Color.White;
                    window.Draw(row);
                    y += 40;
                    rank++;
                }
            }

            var backBtn = new RectangleShape(new Vector2f(300, 60));
            backBtn.Position = new Vector2f(300, 700);
            backBtn.FillColor = new Color(60, 60, 60);
            backBtn.OutlineColor = new Color(200, 200, 200);
            backBtn.OutlineThickness = 2;
            window.Draw(backBtn);

            var backText = new Text("Назад в меню", font, 28);
            backText.Position = new Vector2f(340, 715);
            backText.FillColor = Color.White;
            window.Draw(backText);

            window.Display();
        }

        private static void DrawSetupScreen(RenderWindow window, Font font)
        {
            window.Clear(new Color(30, 30, 30));
            var title = new Text("Введите имена игроков", font, 48);
            title.Position = new Vector2f(220, 150);
            title.FillColor = Color.White;
            window.Draw(title);

            var p1Label = new Text("Игрок 1 (Чёрные):", font, 28);
            p1Label.Position = new Vector2f(250, 250);
            p1Label.FillColor = Color.White;
            window.Draw(p1Label);
            var p1Input = new RectangleShape(new Vector2f(400, 50));
            p1Input.Position = new Vector2f(250, 290);
            p1Input.FillColor = new Color(50, 50, 50);
            p1Input.OutlineColor = inputMode == 1 ? Color.Yellow : new Color(100, 100, 100);
            p1Input.OutlineThickness = 2;
            window.Draw(p1Input);
            var p1Text = new Text(inputMode == 1 ? currentInput : player1Name, font, 24);
            p1Text.Position = new Vector2f(260, 300);
            p1Text.FillColor = Color.White;
            window.Draw(p1Text);

            var p2Label = new Text("Игрок 2 (Красные):", font, 28);
            p2Label.Position = new Vector2f(250, 370);
            p2Label.FillColor = Color.White;
            window.Draw(p2Label);
            var p2Input = new RectangleShape(new Vector2f(400, 50));
            p2Input.Position = new Vector2f(250, 410);
            p2Input.FillColor = new Color(50, 50, 50);
            p2Input.OutlineColor = inputMode == 2 ? Color.Yellow : new Color(100, 100, 100);
            p2Input.OutlineThickness = 2;
            window.Draw(p2Input);
            var p2Text = new Text(inputMode == 2 ? currentInput : player2Name, font, 24);
            p2Text.Position = new Vector2f(260, 420);
            p2Text.FillColor = Color.White;
            window.Draw(p2Text);

            var startBtn = new RectangleShape(new Vector2f(300, 60));
            startBtn.Position = new Vector2f(300, 500);
            startBtn.FillColor = new Color(60, 60, 60);
            startBtn.OutlineColor = new Color(200, 200, 200);
            startBtn.OutlineThickness = 2;
            window.Draw(startBtn);
            var startText = new Text("Начать игру", font, 28);
            startText.Position = new Vector2f(340, 515);
            startText.FillColor = Color.White;
            window.Draw(startText);
            var hint = new Text("Enter - подтвердить, Esc - отмена", font, 20);
            hint.Position = new Vector2f(280, 600);
            hint.FillColor = new Color(180, 180, 180);
            window.Draw(hint);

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
                letter.Position = new Vector2f(PAD + x * CELL + CELL / 2 - letter.GetLocalBounds().Width / 2, PAD + 8 * CELL + 14);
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
                var captureCells = allMoves.Where(m => m.IsCapture)
                                           .Select(m => (m.FromX, m.FromY)).Distinct();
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
                    shadow.Position = new Vector2f(PAD + x * CELL + (CELL - pieceRadius * 2) / 2 + 4,
                                                   PAD + y * CELL + (CELL - pieceRadius * 2) / 2 + 6);
                    shadow.FillColor = new Color(0, 0, 0, 70);
                    window.Draw(shadow);

                    var piece = new CircleShape(pieceRadius);
                    piece.Position = new Vector2f(PAD + x * CELL + (CELL - pieceRadius * 2) / 2,
                                                  PAD + y * CELL + (CELL - pieceRadius * 2) / 2);
                    piece.FillColor = Board.ColorOf(v) == 1 ? Color.Black : new Color(200, 0, 0);
                    piece.OutlineColor = Color.White;
                    piece.OutlineThickness = 2;
                    window.Draw(piece);

                    if (Board.IsKing(v))
                    {
                        DrawCrown(window,
                                  piece.Position.X + pieceRadius,
                                  piece.Position.Y + pieceRadius,
                                  CELL * 0.16f,
                                  new Color(255, 215, 0));
                    }
                }

            string turnInfo = currentTurn == 1 ? $"Ход: {player1Name} (Чёрные)" : $"Ход: {player2Name} (Красные)";
            var nameText = new Text(turnInfo, font, 22);
            nameText.Position = new Vector2f(10, 10);
            nameText.FillColor = currentTurn == 1 ? Color.White : new Color(255, 180, 180);
            window.Draw(nameText);

            var timeText = new Text(FormatTime(timer.Elapsed), font, 22);
            timeText.Position = new Vector2f(760, 10);
            timeText.FillColor = Color.White;
            window.Draw(timeText);

            var countText = new Text($"Black: {board.CountPieces(1)}   Red: {board.CountPieces(2)}", font, 22);
            countText.Position = new Vector2f(300, 860);
            countText.FillColor = Color.White;
            window.Draw(countText);

            window.Display();
        }

        private static void DrawCrown(RenderWindow window, float cx, float cy, float s, Color color)
        {
            float baseW = s * 1.6f;
            float baseH = s * 0.4f;
            float baseX = cx - baseW / 2;
            float baseY = cy + s * 0.2f;

            var rect = new RectangleShape(new Vector2f(baseW, baseH));
            rect.Position = new Vector2f(baseX, baseY);
            rect.FillColor = color;
            rect.OutlineColor = new Color(120, 80, 0);
            rect.OutlineThickness = 1;
            window.Draw(rect);

            float toothW = baseW / 3;
            float toothH = s * 0.9f;
            for (int i = 0; i < 3; i++)
            {
                float tx = baseX + i * toothW;
                var tooth = new ConvexShape(3);
                tooth.SetPoint(0, new Vector2f(tx, baseY));
                tooth.SetPoint(1, new Vector2f(tx + toothW, baseY));
                tooth.SetPoint(2, new Vector2f(tx + toothW / 2, baseY - toothH));
                tooth.FillColor = color;
                tooth.OutlineColor = new Color(120, 80, 0);
                tooth.OutlineThickness = 1;
                window.Draw(tooth);

                float pearlR = toothW * 0.22f;
                var pearl = new CircleShape(pearlR);
                pearl.Position = new Vector2f(tx + toothW / 2 - pearlR, baseY - toothH - pearlR);
                pearl.FillColor = color;
                pearl.OutlineColor = new Color(120, 80, 0);
                pearl.OutlineThickness = 1;
                window.Draw(pearl);
            }
        }

        private static void DrawPauseOverlay(RenderWindow window, Font font)
        {
            var overlay = new RectangleShape(new Vector2f(900, 900));
            overlay.FillColor = new Color(0, 0, 0, 180);
            window.Draw(overlay);
            var pauseText = new Text("ПАУЗА", font, 72);
            pauseText.Position = new Vector2f(320, 300);
            pauseText.FillColor = Color.White;
            window.Draw(pauseText);
            var continueBtn = new RectangleShape(new Vector2f(300, 60));
            continueBtn.Position = new Vector2f(300, 450);
            continueBtn.FillColor = new Color(60, 60, 60);
            continueBtn.OutlineColor = new Color(200, 200, 200);
            continueBtn.OutlineThickness = 2;
            window.Draw(continueBtn);
            var continueText = new Text("Продолжить", font, 28);
            continueText.Position = new Vector2f(340, 465);
            continueText.FillColor = Color.White;
            window.Draw(continueText);
            var hint = new Text("Или нажми Esc", font, 20);
            hint.Position = new Vector2f(370, 540);
            hint.FillColor = new Color(180, 180, 180);
            window.Draw(hint);
            window.Display();
        }

        private static void DrawGameOver(RenderWindow window, Font font, int gameOver)
        {
            var overlay = new RectangleShape(new Vector2f(900, 900));
            overlay.FillColor = new Color(0, 0, 0, 200);
            window.Draw(overlay);
            string winner = gameOver == 1 ? $"{player1Name} ПОБЕДИЛ!" : $"{player2Name} ПОБЕДИЛ!";
            var goText = new Text(winner, font, 56);
            goText.Position = new Vector2f(220, 350);
            goText.FillColor = new Color(255, 200, 50);
            window.Draw(goText);
            var menuBtn = new RectangleShape(new Vector2f(300, 60));
            menuBtn.Position = new Vector2f(300, 500);
            menuBtn.FillColor = new Color(60, 60, 60);
            menuBtn.OutlineColor = new Color(200, 200, 200);
            menuBtn.OutlineThickness = 2;
            window.Draw(menuBtn);
            var menuText = new Text("В меню", font, 28);
            menuText.Position = new Vector2f(370, 515);
            menuText.FillColor = Color.White;
            window.Draw(menuText);
            window.Display();
        }

        private static string FormatTime(TimeSpan t) =>
            $"{(int)t.TotalMinutes:00}:{t.Seconds:00}";
    }
}