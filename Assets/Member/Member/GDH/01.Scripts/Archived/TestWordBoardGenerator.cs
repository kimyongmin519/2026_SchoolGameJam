using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GDH
{
    /// <summary>판에 놓인 단어 하나. 좌표는 왼쪽 위가 (0, 0)이고 아래로 갈수록 y가 커진다.</summary>
    public readonly struct WordPlacement
    {
        public readonly string Word;
        public readonly Vector2Int Start;
        public readonly Vector2Int Direction;

        public WordPlacement(string word, Vector2Int start, Vector2Int direction)
        {
            Word = word;
            Start = start;
            Direction = direction;
        }

        public Vector2Int GetCell(int index) => Start + Direction * index;
    }

    public class WordBoardData
    {
        public readonly char[,] Letters;
        public readonly List<WordPlacement> Placements = new();

        public int Columns => Letters.GetLength(0);
        public int Rows => Letters.GetLength(1);

        public WordBoardData(int columns, int rows)
        {
            Letters = new char[columns, rows];
        }
    }

    /// <summary>
    /// 단어를 가로(→)나 세로(↓)로 한 칸에 한 글자씩 놓고, 남은 칸을 무작위 글자로 채운다.
    /// 단어끼리는 같은 글자인 칸에서만 겹칠 수 있다.
    /// </summary>
    public static class TestWordBoardGenerator
    {
        private const char Empty = '\0';
        private const int MaxAttempts = 10;

        private static readonly Vector2Int[] Directions = { new(1, 0), new(0, 1) };

        public static WordBoardData Generate(IEnumerable<string> words, int columns, int rows, int wordCount,
            float overlapChance, System.Random random)
        {
            List<string> candidates = words.Select(Clean).Where(word => word.Length > 0).Distinct().ToList();
            if (candidates.Count == 0)
                throw new ArgumentException("판에 넣을 단어가 없습니다.", nameof(words));

            int longestSide = Mathf.Max(columns, rows);
            List<string> usable = candidates.Where(word => word.Length <= longestSide).ToList();
            int targetCount = Mathf.Min(wordCount, usable.Count);

            // 앞 단어의 위치에 따라 뒤 단어의 자리가 없을 수 있어, 몇 번 시도해 가장 많이 놓인 판을 쓴다.
            WordBoardData best = null;
            for (int i = 0; i < MaxAttempts; i++)
            {
                WordBoardData board = PlaceWords(usable, columns, rows, targetCount, overlapChance, random);
                if (best == null || board.Placements.Count > best.Placements.Count)
                    best = board;
                if (best.Placements.Count == targetCount)
                    break;
            }

            FillEmptyCells(best, string.Concat(candidates), random);
            return best;
        }

        // 띄어쓰기를 없애고, 자모가 분리된 한글(NFD)을 한 글자로 합친다.
        private static string Clean(string word)
        {
            return string.Concat((word ?? string.Empty).Where(letter => !char.IsWhiteSpace(letter))).Normalize();
        }

        private static WordBoardData PlaceWords(List<string> words, int columns, int rows, int targetCount,
            float overlapChance, System.Random random)
        {
            WordBoardData board = new(columns, rows);

            // 무작위로 고른 뒤, 자리를 찾기 어려운 긴 단어부터 놓는다.
            IEnumerable<string> picked = words.OrderBy(_ => random.Next()).Take(targetCount)
                .OrderByDescending(word => word.Length);

            foreach (string word in picked)
            {
                if (TryFindPlacement(board, word, overlapChance, random, out WordPlacement placement) == false)
                    continue;

                for (int i = 0; i < word.Length; i++)
                {
                    Vector2Int cell = placement.GetCell(i);
                    board.Letters[cell.x, cell.y] = word[i];
                }
                board.Placements.Add(placement);
            }

            return board;
        }

        private static bool TryFindPlacement(WordBoardData board, string word, float overlapChance,
            System.Random random, out WordPlacement placement)
        {
            List<WordPlacement> separate = new();
            List<WordPlacement> overlapping = new();

            foreach (Vector2Int direction in Directions)
            {
                int lastX = board.Columns - 1 - direction.x * (word.Length - 1);
                int lastY = board.Rows - 1 - direction.y * (word.Length - 1);

                for (int x = 0; x <= lastX; x++)
                {
                    for (int y = 0; y <= lastY; y++)
                    {
                        WordPlacement candidate = new(word, new Vector2Int(x, y), direction);
                        int sharedCount = CountSharedCells(board, candidate);

                        if (sharedCount == 0)
                            separate.Add(candidate);
                        // 모든 칸이 겹치면 다른 단어 속에 완전히 묻히므로 제외한다.
                        else if (sharedCount > 0 && sharedCount < word.Length)
                            overlapping.Add(candidate);
                    }
                }
            }

            bool useOverlap = separate.Count == 0 || random.NextDouble() < overlapChance;
            List<WordPlacement> options = useOverlap && overlapping.Count > 0 ? overlapping : separate;

            placement = options.Count > 0 ? options[random.Next(options.Count)] : default;
            return options.Count > 0;
        }

        /// <returns>같은 글자로 겹치는 칸 수. 다른 글자와 부딪히면 -1.</returns>
        private static int CountSharedCells(WordBoardData board, WordPlacement placement)
        {
            int sharedCount = 0;
            for (int i = 0; i < placement.Word.Length; i++)
            {
                Vector2Int cell = placement.GetCell(i);
                char current = board.Letters[cell.x, cell.y];

                if (current == Empty)
                    continue;
                if (current != placement.Word[i])
                    return -1;
                sharedCount++;
            }
            return sharedCount;
        }

        private static void FillEmptyCells(WordBoardData board, string letters, System.Random random)
        {
            for (int x = 0; x < board.Columns; x++)
            {
                for (int y = 0; y < board.Rows; y++)
                {
                    if (board.Letters[x, y] == Empty)
                        board.Letters[x, y] = letters[random.Next(letters.Length)];
                }
            }
        }
    }
}
