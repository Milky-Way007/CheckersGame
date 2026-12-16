using System;
using System.Collections.Generic;
using System.Linq;

namespace CheckersGame
{
    // Уровни сложности бота
    public enum BotDifficulty
    {
        Easy,    // Новичок — случайные ходы
        Medium,  // Средний — базовая эвристика
        Hard     // Продвинутый — эвристика + lookahead на 1 ход
    }

    internal class Bot
    {
        public static Move GetMove(Board board, int player, BotDifficulty difficulty = BotDifficulty.Medium)
        {
            List<Move> allMoves = board.GetAllValidMoves(player);
            if (allMoves.Count == 0)
                return null;

            switch (difficulty)
            {
                case BotDifficulty.Easy:
                    return GetEasyMove(allMoves);
                case BotDifficulty.Medium:
                    return GetMediumMove(allMoves, board, player);
                case BotDifficulty.Hard:
                    return GetHardMove(allMoves, board, player);
                default:
                    return GetMediumMove(allMoves, board, player);
            }
        }

        // ============================================================
        // НОВИЧОК: случайный ход из доступных
        // ============================================================
        private static Move GetEasyMove(List<Move> moves)
        {
            Random rnd = new Random();
            return moves[rnd.Next(moves.Count)];
        }

        // ============================================================
        // СРЕДНИЙ: эвристика оценки одного хода
        // ============================================================
        private static Move GetMediumMove(List<Move> moves, Board board, int player)
        {
            var scored = moves.Select(m => new
            {
                Move = m,
                Score = EvaluateMove(m, board, player)
            }).ToList();

            int maxScore = scored.Max(s => s.Score);
            var best = scored.Where(s => s.Score == maxScore).Select(s => s.Move).ToList();

            Random rnd = new Random();
            return best[rnd.Next(best.Count)];
        }

        // ============================================================
        // ПРОДВИНУТЫЙ: эвристика + lookahead на 1 ход
        // Бот симулирует свой ход, затем лучший ответ противника,
        // и выбирает ход с максимальной разницей позиций.
        // ============================================================
        private static Move GetHardMove(List<Move> moves, Board board, int player)
        {
            int opponent = 3 - player;
            int bestScore = int.MinValue;
            var bestMoves = new List<Move>();
            Random rnd = new Random();

            foreach (var move in moves)
            {
                // Симулируем ход бота
                Board simBoard = CloneBoard(board);
                simBoard.ApplyMove(move);

                int myScore = EvaluatePosition(simBoard, player);

                // Смотрим лучший ответ противника
                var opponentMoves = simBoard.GetAllValidMoves(opponent);
                int opponentBestScore = int.MinValue;
                if (opponentMoves.Count > 0)
                {
                    foreach (var oppMove in opponentMoves)
                    {
                        Board simBoard2 = CloneBoard(simBoard);
                        simBoard2.ApplyMove(oppMove);
                        int oppScore = EvaluatePosition(simBoard2, opponent);
                        if (oppScore > opponentBestScore)
                            opponentBestScore = oppScore;
                    }
                }

                // Итоговый счёт: моя позиция минус лучшая позиция противника
                int finalScore = myScore - opponentBestScore;

                if (finalScore > bestScore)
                {
                    bestScore = finalScore;
                    bestMoves.Clear();
                    bestMoves.Add(move);
                }
                else if (finalScore == bestScore)
                {
                    bestMoves.Add(move);
                }
            }

            return bestMoves[rnd.Next(bestMoves.Count)];
        }

        // Оценка позиции: материал + дамки + центр
        private static int EvaluatePosition(Board board, int player)
        {
            int score = 0;
            for (int y = 0; y < 8; y++)
            {
                for (int x = 0; x < 8; x++)
                {
                    int v = board.Cells[y, x];
                    if (v == Board.EMPTY) continue;

                    int color = Board.ColorOf(v);
                    bool isKing = Board.IsKing(v);
                    int value = isKing ? 5 : 3;

                    if (color == player)
                    {
                        score += value;
                        if (isKing) score += 2;
                        if (x >= 2 && x <= 5 && y >= 2 && y <= 5) score += 1;
                    }
                    else
                    {
                        score -= value;
                        if (isKing) score -= 2;
                        if (x >= 2 && x <= 5 && y >= 2 && y <= 5) score -= 1;
                    }
                }
            }
            return score;
        }

        // Клонирование доски для симуляции
        private static Board CloneBoard(Board original)
        {
            var clone = new Board();
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                    clone.Cells[y, x] = original.Cells[y, x];
            return clone;
        }

        // Эвристика одного хода (для Medium)
        private static int EvaluateMove(Move move, Board board, int player)
        {
            int score = 0;

            if (move.IsCapture)
                score += move.Captured.Count * 10;

            int lastRank = player == 1 ? 7 : 0;
            if (move.ToY == lastRank && !Board.IsKing(board.Cells[move.FromY, move.FromX]))
                score += 15;

            if (move.ToX >= 2 && move.ToX <= 5 && move.ToY >= 2 && move.ToY <= 5)
                score += 2;

            int forward = player == 1 ? move.ToY - move.FromY : move.FromY - move.ToY;
            score += forward;

            if (move.ToX == 0 || move.ToX == 7)
                score -= 1;

            return score;
        }
    }
}