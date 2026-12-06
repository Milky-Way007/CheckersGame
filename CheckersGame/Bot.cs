using System;
using System.Collections.Generic;

namespace CheckersGame
{
    internal class Bot
    {
        // Метод выбирает ход за бота.
        // board  — текущее состояние доски
        // player — за кого играет бот (1 = чёрные, 2 = красные)
        public static Move GetMove(Board board, int player)
        {
            // 1. Собираем ВСЕ возможные ходы бота со всех клеток
            List<Move> allMoves = GetAllMoves(board, player);

            // 2. Если ходов нет — бот проиграл, возвращаем null
            if (allMoves.Count == 0)
                return null;

            // 3. Разделяем ходы на "со взятием" и "обычные"
            //    По правилам шашек взятие обязательно — если есть ход со взятием,
            //    бот должен выбрать его, а не просто пойти.
            List<Move> captures = new List<Move>();
            List<Move> simple = new List<Move>();

            foreach (var move in allMoves)
            {
                if (move.IsCapture)
                    captures.Add(move);
                else
                    simple.Add(move);
            }

            // 4. Выбираем ход: если есть взятия — берём случайное из них,
            //    иначе — случайный обычный ход
            List<Move> pool = captures.Count > 0 ? captures : simple;

            Random rnd = new Random();
            int index = rnd.Next(pool.Count);   // случайный индекс от 0 до pool.Count-1
            return pool[index];
        }

        // Вспомогательный метод: перебирает все клетки доски и собирает
        // все допустимые ходы для указанного игрока.
        private static List<Move> GetAllMoves(Board board, int player)
        {
            List<Move> result = new List<Move>();

            for (int y = 0; y < 8; y++)
            {
                for (int x = 0; x < 8; x++)
                {
                    // Если на клетке стоит шашка нашего игрока —
                    // спрашиваем у доски, какие у неё ходы
                    if (Board.ColorOf(board.Cells[y, x]) == player)
                    {
                        List<Move> moves = board.GetValidMoves(x, y, player);
                        result.AddRange(moves);   // добавляем все найденные ходы в общий список
                    }
                }
            }

            return result;
        }
    }
}
