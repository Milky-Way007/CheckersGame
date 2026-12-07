using SFML.Graphics;
using SFML.Window;
using SFML.System;
using System;
using System.Collections.Generic;
using System.Diagnostics;


namespace CheckersGame
{
    public class Program
    {
        // Геометрия доски
        const int CELL = 100;
        const int PAD = 50;
        const int BOT_PLAYER = 2; // бот играет за красных

        public static void Main()
        {
            var board = new Board();
            board.SetupBoard();

            var window = new RenderWindow(new VideoMode(900, 900), "English Checkers");
            window.Closed += (s, e) => window.Close();

            //  Issue #2: фиксированный View, чтобы шашки оставались круглыми при изменении размера окна
            window.SetView(new View(new FloatRect(0, 0, 900, 900)));
            window.Resized += (s, e) =>
            {
                var view = new View(new FloatRect(0, 0, 900, 900));
                window.SetView(view);
            };

            Font font = new Font("assets/Roboto-Regular.ttf");

            int currentTurn = 1;          // первыми ходят ЧЁРНЫЕ (игрок)
            int selectedX = -1, selectedY = -1;
            var validMoves = new List<Move>();
            int gameOver = -1;            // -1 = игра идёт

            var timer = new Stopwatch();
            timer.Start();

            window.MouseButtonPressed += (s, e) =>
            {
                if (e.Button != Mouse.Button.Left || gameOver != -1) return;
                if (currentTurn != 1) return; // ход игрока

                var mp = Mouse.GetPosition(window);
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
            };

            while (window.IsOpen)
            {
                window.DispatchEvents();

                // Ход бота
                if (currentTurn == BOT_PLAYER && gameOver == -1)
                {
                    System.Threading.Thread.Sleep(1500);

                    var botMove = Bot.GetMove(board, BOT_PLAYER);
                    if (botMove != null)
                    {
                        System.Threading.Thread.Sleep(1500);

                        board.ApplyMove(botMove);
                        currentTurn = 1;
                        gameOver = board.CheckGameOver(currentTurn);

                        //задержка
                        System.Threading.Thread.Sleep(1500);
                    }
                    else
                    {
                        gameOver = 1;
                    }
                }

                window.Clear(new Color(119, 149, 86));

                // Рамка
                var frame = new RectangleShape(new Vector2f(900, 900));
                frame.FillColor = new Color(101, 67, 33);
                window.Draw(frame);

                // Клетки
                for (int y = 0; y < 8; y++)
                    for (int x = 0; x < 8; x++)
                    {
                        var sq = new RectangleShape(new Vector2f(CELL, CELL));
                        sq.Position = new Vector2f(PAD + x * CELL, PAD + y * CELL);
                        sq.FillColor = ((x + y) % 2 == 0)
                            ? new Color(240, 217, 181) : new Color(60, 40, 20);
                        window.Draw(sq);
                    }

                // Подсветка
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
                        dot.FillColor = m.IsCapture ? new Color(255, 80, 80, 200)
                                                     : new Color(0, 255, 0, 150);
                        dot.Position = new Vector2f(PAD + m.ToX * CELL + 35, PAD + m.ToY * CELL + 35);
                        window.Draw(dot);
                    }
                }

                // Шашки
                for (int y = 0; y < 8; y++)
                    for (int x = 0; x < 8; x++)
                    {
                        int v = board.Cells[y, x];
                        if (v == Board.EMPTY) continue;

                        // Issue #2: радиус зависит от размера клетки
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

                // HUD
                //Issue #3: динамический текст о ходе
                string turnInfo = currentTurn == 1 ? "Ход: Чёрные (вы)" : "Ход: Красные (бот)";
                var nameText = new Text(turnInfo, font, 22);
                nameText.Position = new Vector2f(10, 10);
                nameText.FillColor = currentTurn == 1 ? Color.White : new Color(255, 180, 180);
                window.Draw(nameText);

                var timeText = new Text(FormatTime(timer.Elapsed), font, 22);
                timeText.Position = new Vector2f(760, 10);
                timeText.FillColor = Color.White;
                window.Draw(timeText);

                var countText = new Text($"Black: {board.CountPieces(1)}   Red: {board.CountPieces(2)}",
                                         font, 22);
                countText.Position = new Vector2f(300, 860);
                countText.FillColor = Color.White;
                window.Draw(countText);

                // Конец игры
                if (gameOver != -1)
                {
                    var overlay = new RectangleShape(new Vector2f(900, 900));
                    overlay.FillColor = new Color(0, 0, 0, 160);
                    window.Draw(overlay);

                    string winner = gameOver == 1 ? "BLACK (you) WINS!" : "RED (bot) WINS!";
                    var goText = new Text(winner, font, 40);
                    goText.Position = new Vector2f(450 - goText.GetLocalBounds().Width / 2f, 430);
                    goText.FillColor = Color.White;
                    window.Draw(goText);
                }

                window.Display();
            }
        }

        private static string FormatTime(TimeSpan t) =>
            $"{(int)t.TotalMinutes:00}:{t.Seconds:00}";
    }
}