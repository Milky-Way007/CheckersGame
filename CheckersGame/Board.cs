using System.Collections.Generic;

namespace CheckersGame
{
    public class Board
    {
        public const int EMPTY = 0;
        public const int BLACK = 1;
        public const int RED = 2;
        public const int BLACK_KING = 3;
        public const int RED_KING = 4;

        public int[,] Cells = new int[8, 8];

        // Начальная расстановка шашек
        public void SetupBoard()
        {
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                {
                    Cells[y, x] = EMPTY;
                    if ((x + y) % 2 != 0)  // только тёмные клетки
                    {
                        if (y < 3) Cells[y, x] = BLACK;
                        else if (y > 4) Cells[y, x] = RED;
                    }
                }
        }

        public static int ColorOf(int v) =>
            (v == BLACK || v == BLACK_KING) ? 1 :
            (v == RED || v == RED_KING) ? 2 : 0;

        public static bool IsKing(int v) => v == BLACK_KING || v == RED_KING;

        public static bool IsEnemy(int v, int player) =>
            ColorOf(v) != 0 && ColorOf(v) != player;

        private static int ForwardDir(int player) => player == 1 ? 1 : -1;
        private static int LastRank(int player) => player == 1 ? 7 : 0;

        private static (int dx, int dy)[] Directions(int player, bool isKing)
        {
            if (isKing)
                return new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) };
            int dy = ForwardDir(player);
            return new[] { (-1, dy), (1, dy) };
        }

        public bool IsValidCell(int x, int y) => x >= 0 && x < 8 && y >= 0 && y < 8;

        // Ходы ОДНОЙ шашки (включая серийные взятия)
        public List<Move> GetValidMoves(int sx, int sy, int player)
        {
            var result = new List<Move>();
            if (ColorOf(Cells[sy, sx]) != player) return result;

            var captured = new HashSet<(int, int)>();
            var path = new List<(int, int)>();
            FindJumps(sx, sy, IsKing(Cells[sy, sx]), player, sx, sy, captured, path, result);

            if (result.Count > 0) return result;  // есть взятия — только они

            bool king = IsKing(Cells[sy, sx]);
            foreach (var (dx, dy) in Directions(player, king))
            {
                int nx = sx + dx, ny = sy + dy;
                if (IsValidCell(nx, ny) && Cells[ny, nx] == EMPTY)
                    result.Add(new Move { FromX = sx, FromY = sy, ToX = nx, ToY = ny });
            }
            return result;
        }

        //МЕТОД: все ходы игрока с учётом обязательного взятия
        // Если хоть одна шашка может рубить — возвращаем только рубки
        public List<Move> GetAllValidMoves(int player)
        {
            var allMoves = new List<Move>();
            var captureMoves = new List<Move>();

            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                {
                    if (ColorOf(Cells[y, x]) == player)
                    {
                        foreach (var move in GetValidMoves(x, y, player))
                        {
                            allMoves.Add(move);
                            if (move.IsCapture)
                                captureMoves.Add(move);
                        }
                    }
                }

            if (captureMoves.Count > 0)
                return captureMoves;   // обязательное взятие
            return allMoves;
        }

        // Рекурсия для серийных взятий
        private void FindJumps(int x, int y, bool isKing, int player,
                               int ox, int oy, HashSet<(int, int)> captured,
                               List<(int, int)> path, List<Move> result)
        {
            bool found = false;
            foreach (var (dx, dy) in Directions(player, isKing))
            {
                int mx = x + dx, my = y + dy;
                int lx = x + 2 * dx, ly = y + 2 * dy;
                if (!IsValidCell(mx, my) || !IsValidCell(lx, ly)) continue;
                if (captured.Contains((mx, my))) continue;
                if (!IsEnemy(Cells[my, mx], player)) continue;
                if (Cells[ly, lx] != EMPTY) continue;

                found = true;
                captured.Add((mx, my));
                path.Add((mx, my));

                if (!isKing && ly == LastRank(player))
                {
                    result.Add(new Move
                    {
                        FromX = ox,
                        FromY = oy,
                        ToX = lx,
                        ToY = ly,
                        Captured = new List<(int, int)>(path)
                    });
                }
                else
                {
                    FindJumps(lx, ly, isKing, player, ox, oy, captured, path, result);
                }

                path.RemoveAt(path.Count - 1);
                captured.Remove((mx, my));
            }

            if (!found && path.Count > 0)
            {
                result.Add(new Move
                {
                    FromX = ox,
                    FromY = oy,
                    ToX = x,
                    ToY = y,
                    Captured = new List<(int, int)>(path)
                });
            }
        }

        public void ApplyMove(Move m)
        {
            int v = Cells[m.FromY, m.FromX];
            Cells[m.FromY, m.FromX] = EMPTY;
            foreach (var (cx, cy) in m.Captured) Cells[cy, cx] = EMPTY;

            int player = ColorOf(v);
            if (!IsKing(v) && m.ToY == LastRank(player))
                v = (player == 1) ? BLACK_KING : RED_KING;

            Cells[m.ToY, m.ToX] = v;
        }

        public int CountPieces(int player)
        {
            int c = 0;
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                    if (ColorOf(Cells[y, x]) == player) c++;
            return c;
        }

        public bool HasAnyMove(int player)
        {
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                    if (ColorOf(Cells[y, x]) == player && GetValidMoves(x, y, player).Count > 0)
                        return true;
            return false;
        }

        public int CheckGameOver(int currentTurn)
        {
            if (CountPieces(currentTurn) == 0 || !HasAnyMove(currentTurn))
                return (currentTurn == 1) ? 2 : 1;
            return -1;
        }
    }
}