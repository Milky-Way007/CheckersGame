using System;
using System.Collections.Generic;
using System.Linq;

namespace CheckersGame
{
    internal class Bot
    {
        // Метод выбирает ход за бота с учётом простой эвристики.
        // board  — текущее состояние доски
        // player — за кого играет бот (1 = чёрные, 2 = красные)
        public static Move GetMove(Board board, int player)
        {
            // 1. Получаем все допустимые ходы (метод уже учитывает обязательное взятие)
            List<Move> allMoves = board.GetAllValidMoves(player);

            // 2. Если ходов нет — бот проиграл
            if (allMoves.Count == 0)
                return null;

            // 3. Оцениваем каждый ход и выбираем лучший
            return SelectBestMove(allMoves, board, player);
        }

        // Выбор лучшего хода: считаем "полезность" каждого и берём максимум
        private static Move SelectBestMove(List<Move> moves, Board board, int player)
        {
            // Превращаем каждый ход в пару (ход, балл)
            var scored = moves.Select(m => new
            {
                Move = m,
                Score = EvaluateMove(m, board, player)
            }).ToList();

            // Максимальный балл
            int maxScore = scored.Max(s => s.Score);

            // Все ходы с максимальным баллом (может быть несколько одинаково хороших)
            var best = scored.Where(s => s.Score == maxScore).Select(s => s.Move).ToList();

            // Среди равных выбираем случайный — чтобы бот не был предсказуемым
            Random rnd = new Random();
            return best[rnd.Next(best.Count)];
        }

        // Оценка "полезности" хода. Чем больше балл — тем лучше ход.
        private static int EvaluateMove(Move move, Board board, int player)
        {
            int score = 0;

            // 1. Взятие — главный приоритет. +10 за каждую съеденную шашку.
            //    Серийное взятие (несколько шашек) получит больше баллов автоматически.
            if (move.IsCapture)
            {
                score += move.Captured.Count * 10;
            }

            // 2. Превращение в дамку — очень выгодно (+15)
            int lastRank = player == 1 ? 7 : 0;
            if (move.ToY == lastRank && !Board.IsKing(board.Cells[move.FromY, move.FromX]))
            {
                score += 15;
            }

            // 3. Центр доски даёт больше ходов (+2), чем края
            if (move.ToX >= 2 && move.ToX <= 5 && move.ToY >= 2 && move.ToY <= 5)
            {
                score += 2;
            }

            // 4. Бонус за продвижение вперёд (идём к дамке)
            int forward = player == 1 ? move.ToY - move.FromY : move.FromY - move.ToY;
            score += forward;

            // 5. Штраф за уход на край доски (меньше манёвров)
            if (move.ToX == 0 || move.ToX == 7)
            {
                score -= 1;
            }

            return score;
        }
    }
}