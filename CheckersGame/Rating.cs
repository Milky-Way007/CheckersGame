using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CheckersGame
{
    // Класс хранит статистику побед/поражений игроков в файле rating.txt
    public class Rating
    {
        // Путь к файлу сохранения (рядом с exe)
        const string FilePath = "rating.txt";

        // Словарь: имя игрока -> количество побед
        public Dictionary<string, int> Wins = new Dictionary<string, int>();
        // Словарь: имя игрока -> количество поражений
        public Dictionary<string, int> Losses = new Dictionary<string, int>();

        // Загрузка рейтинга из файла при старте игры
        public void Load()
        {
            Wins.Clear();
            Losses.Clear();

            // Если файла ещё нет — начинаем с пустого рейтинга
            if (!File.Exists(FilePath)) return;

            foreach (var line in File.ReadAllLines(FilePath))
            {
                // Формат строки: "Имя;победы;поражения"
                var parts = line.Split(';');
                if (parts.Length != 3) continue;

                string name = parts[0];
                if (int.TryParse(parts[1], out int w) && int.TryParse(parts[2], out int l))
                {
                    Wins[name] = w;
                    Losses[name] = l;
                }
            }
        }

        // Сохранение рейтинга в файл
        public void Save()
        {
            var lines = new List<string>();
            // Собираем все имена (кто-то мог только проигрывать)
            var allNames = Wins.Keys.Union(Losses.Keys).Distinct();

            foreach (var name in allNames)
            {
                int w = Wins.ContainsKey(name) ? Wins[name] : 0;
                int l = Losses.ContainsKey(name) ? Losses[name] : 0;
                lines.Add($"{name};{w};{l}");
            }

            File.WriteAllLines(FilePath, lines);
        }

        // Записать результат партии: победа + поражение
        // Имя "Бот" в рейтинг не добавляем
        public void RecordGame(string winner, string loser)
        {
            if (winner != "Бот")
                Wins[winner] = (Wins.ContainsKey(winner) ? Wins[winner] : 0) + 1;

            if (loser != "Бот")
                Losses[loser] = (Losses.ContainsKey(loser) ? Losses[loser] : 0) + 1;

            Save();
        }

        // Получить топ-N игроков по победам
        public List<(string name, int wins, int losses)> GetTop(int n)
        {
            var allNames = Wins.Keys.Union(Losses.Keys).Distinct();
            var list = allNames.Select(name =>
            {
                int w = Wins.ContainsKey(name) ? Wins[name] : 0;
                int l = Losses.ContainsKey(name) ? Losses[name] : 0;
                return (name, w, l);
            })
            .OrderByDescending(x => x.Item2)  // сортировка по победам
            .Take(n)
            .ToList();

            return list;
        }
    }
}
