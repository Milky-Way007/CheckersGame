using SFML.Graphics;
using SFML.Window;
using SFML.System;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace CheckersGame
{
    // Перечисление состояний игры
    public enum GameState
    {
        Menu,       // Главное меню
        Playing,    // Активная игра
        Paused,     // Пауза
        GameOver    // Конец игры
    }

    // Класс для кнопки меню
    public class MenuButton
    {
        public RectangleShape Shape;  // Визуальная часть кнопки
        public Text Label;            // Текст на кнопке
        public string Action;         // Действие при клике ("play_bot", "play_pvp", "exit")

        public MenuButton(float x, float y, float width, float height, string text, string action, Font font)
        {
            Shape = new RectangleShape(new Vector2f(width, height));
            Shape.Position = new Vector2f(x, y);
            Shape.FillColor = new Color(60, 60, 60);  // Серый цвет кнопки
            Shape.OutlineColor = new Color(200, 200, 200);
            Shape.OutlineThickness = 2;

            Label = new Text(text, font, 28);
            Label.Position = new Vector2f(x + 20, y + 15);
            Label.FillColor = Color.White;

            Action = action;
        }

        // Проверка, попал ли курсор в кнопку
        public bool IsHovered(Vector2f mousePos)
        {
            return mousePos.X >= Shape.Position.X &&
                   mousePos.X <= Shape.Position.X + Shape.Size.X &&
                   mousePos.Y >= Shape.Position.Y &&
                   mousePos.Y <= Shape.Position.Y + Shape.Size.Y;
        }

        // Отрисовка кнопки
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

        // Список кнопок меню
        static List<MenuButton> menuButtons = new List<MenuButton>();

        public static void Main()
        {
            var board = new Board();
            board.SetupBoard();

            var window = new RenderWindow(new VideoMode(900, 900), "English Checkers");
            window.Closed += (s, e) => window.Close();

            window.SetView(new View(new FloatRect(0, 0, 900, 900)));
            window.Resized += (s, e) =>
            {
                var view = new View(new FloatRect(0, 0, 900, 900));
                window.SetView(view);
            };

            Font font = new Font("assets/Roboto-Regular.ttf");

            int currentTurn = 1;
            int selectedX = -1, selectedY = -1;
            var validMoves = new List<Move>();
            int gameOver = -1;
            var timer = new Stopwatch();
            timer.Start();

            GameState gameState = GameState.Menu;  // Начинаем с меню!

            // Создаём кнопки меню
            menuButtons.Clear();
            menuButtons.Add(new MenuButton(300, 300, 300, 60, "Играть против бота", "play_bot", font));
            menuButtons.Add(new MenuButton(300, 400, 300, 60, "Играть вдвоём", "play_pvp", font));
            menuButtons.Add(new MenuButton(300, 500, 300, 60, "Выход", "exit", font));

            // Обработка кликов мыши
            window.MouseButtonPressed += (s, e) =>
            {
                if (e.Button != Mouse.Button.Left) return;

                var mp = Mouse.GetPosition(window);
                Vector2f mousePos = new Vector2f(mp.X, mp.Y);

                if (gameState == GameState.Menu)
                {
                    // Проверяем клик по кнопкам меню
                    foreach (var button in menuButtons)
                    {
                        if (button.IsHovered(mousePos))
                        {
                            if (button.Action == "play_bot")
                            {
                                // Сброс игры и переход в режим игры
                                board.SetupBoard();
                                currentTurn = 1;
                                gameOver = -1;
                                timer.Restart();
                                gameState = GameState.Playing;
                            }
                            else if (button.Action == "play_pvp")
                            {
                                // Пока заглушка - потом добавим ввод имён
                                board.SetupBoard();
                                currentTurn = 1;
                                gameOver = -1;
                                timer.Restart();
                                gameState = GameState.Playing;
                            }
                            else if (button.Action == "exit")
                            {
                                window.Close();
                            }
                            break;
                        }
                    }
                }
                else if (gameState == GameState.Playing)
                {
                    // Логика ходов в игре (только для игрока 1)
                    if (gameOver != -1 || currentTurn != 1) return;

                    if (mp.X < PAD || mp.X >= PAD + 8 * CELL ||
                        mp.Y < PAD || mp.Y >= PAD + 8 * CELL) return;

                    int gx = (mp.X - PAD) / CELL;
                    int gy = (mp.Y - PAD) / CELL;

                    if (selectedX != -1)
                    {
                        var move = validMoves.Find(m => m.ToX == gx && m.ToY == gy);
                        if (move != null)
                        {
                            board.ApplyMove(move);
                            selectedX = selectedY = -1;
                            validMoves.Clear();
                            currentTurn = 2;
                            gameOver = board.CheckGameOver(currentTurn);
                            return;
                        }
                    }

                    if (Board.ColorOf(board.Cells[gy, gx]) == currentTurn)
                    {
                        selectedX = gx; selectedY = gy;
                        validMoves = board.GetValidMoves(gx, gy, currentTurn);
                    }
                    else
                    {
                        selectedX = selectedY = -1;
                        validMoves.Clear();
                    }
                }
                else if (gameState == GameState.Paused)
                {
                    // Клик по кнопке "Продолжить" на паузе
                    if (mousePos.X >= 300 && mousePos.X <= 600 &&
                        mousePos.Y >= 450 && mousePos.Y <= 510)
                    {
                        gameState = GameState.Playing;
                    }
                }
                else if (gameState == GameState.GameOver)
                {
                    // Клик по кнопке "В меню" после конца игры
                    if (mousePos.X >= 300 && mousePos.X <= 600 &&
                        mousePos.Y >= 500 && mousePos.Y <= 560)
                    {
                        gameState = GameState.Menu;
                    }
                }
            };

            // Обработка клавиш (Esc для паузы)
            window.KeyPressed += (s, e) =>
            {
                if (e.Code == Keyboard.Key.Escape)
                {
                    if (gameState == GameState.Playing)
                        gameState = GameState.Paused;
                    else if (gameState == GameState.Paused)
                        gameState = GameState.Playing;
                }
            };

            // Главный цикл
            while (window.IsOpen)
            {
                window.DispatchEvents();

                switch (gameState)
                {
                    case GameState.Menu:
                        DrawMenu(window, font);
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
                }
            }
        }

        // логика игры
        private static void UpdateGame(Board board, ref int currentTurn, ref int gameOver, ref GameState gameState)
        {
            if (currentTurn == BOT_PLAYER && gameOver == -1)
            {
                var botMove = Bot.GetMove(board, BOT_PLAYER);
                if (botMove != null)
                {
                    board.ApplyMove(botMove);
                    currentTurn = 1;
                    gameOver = board.CheckGameOver(currentTurn);
                    System.Threading.Thread.Sleep(1500);
                }
                else
                {
                    gameOver = 1;
                }
            }

            if (gameOver != -1)
            {
                gameState = GameState.GameOver;
            }
        }

        // отрисовка меню
        private static void DrawMenu(RenderWindow window, Font font)
        {
            window.Clear(new Color(30, 30, 30));  // Тёмный фон

            // Заголовок
            var title = new Text("CHECKERS GAME", font, 56);
            title.Position = new Vector2f(250, 150);
            title.FillColor = new Color(255, 200, 50);  // Золотой цвет
            window.Draw(title);

            // Подзаголовок
            var subtitle = new Text("Выбери режим игры", font, 28);
            subtitle.Position = new Vector2f(320, 230);
            subtitle.FillColor = new Color(200, 200, 200);
            window.Draw(subtitle);

            // Рисуем кнопки
            foreach (var button in menuButtons)
            {
                button.Draw(window);
            }

            window.Display();
        }

        // отрисовка игры
        private static void DrawGame(RenderWindow window, Board board, Font font,
                                      int selectedX, int selectedY, List<Move> validMoves,
                                      int currentTurn, Stopwatch timer, int gameOver)
        {
            window.Clear(new Color(119, 149, 86));

            var frame = new RectangleShape(new Vector2f(900, 900));
            frame.FillColor = new Color(101, 67, 33);
            window.Draw(frame);

            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                {
                    var sq = new RectangleShape(new Vector2f(CELL, CELL));
                    sq.Position = new Vector2f(PAD + x * CELL, PAD + y * CELL);
                    sq.FillColor = ((x + y) % 2 == 0)
                        ? new Color(240, 217, 181) : new Color(60, 40, 20);
                    window.Draw(sq);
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
                    var piece = new CircleShape(pieceRadius);
                    piece.Position = new Vector2f(PAD + x * CELL + (CELL - pieceRadius * 2) / 2,
                                                  PAD + y * CELL + (CELL - pieceRadius * 2) / 2);
                    piece.FillColor = Board.ColorOf(v) == 1 ? Color.Black : new Color(200, 0, 0);
                    piece.OutlineColor = Color.White;
                    piece.OutlineThickness = 2;
                    window.Draw(piece);

                    if (Board.IsKing(v))
                    {
                        var k = new Text("K", font, 34);
                        k.Position = new Vector2f(PAD + x * CELL + 38, PAD + y * CELL + 20);
                        k.FillColor = Board.ColorOf(v) == 1 ? Color.White : Color.Black;
                        window.Draw(k);
                    }
                }

            string turnInfo = currentTurn == 1 ? "Ход: Чёрные" : "Ход: Красные";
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

        // пауза
        private static void DrawPauseOverlay(RenderWindow window, Font font)
        {
            var overlay = new RectangleShape(new Vector2f(900, 900));
            overlay.FillColor = new Color(0, 0, 0, 180);
            window.Draw(overlay);

            var pauseText = new Text("ПАУЗА", font, 72);
            pauseText.Position = new Vector2f(320, 300);
            pauseText.FillColor = Color.White;
            window.Draw(pauseText);

            // Кнопка "Продолжить"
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

        // конец игры
        private static void DrawGameOver(RenderWindow window, Font font, int gameOver)
        {
            var overlay = new RectangleShape(new Vector2f(900, 900));
            overlay.FillColor = new Color(0, 0, 0, 200);
            window.Draw(overlay);

            string winner = gameOver == 1 ? "ЧЁРНЫЕ ПОБЕДИЛИ!" : "КРАСНЫЕ ПОБЕДИЛИ!";
            var goText = new Text(winner, font, 56);
            goText.Position = new Vector2f(220, 350);
            goText.FillColor = new Color(255, 200, 50);
            window.Draw(goText);

            // Кнопка "В меню"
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