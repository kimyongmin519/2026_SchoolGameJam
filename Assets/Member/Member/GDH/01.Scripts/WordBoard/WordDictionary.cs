using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GDH
{
    public class WordDictionary
    {
        private HashSet<string> _words = new HashSet<string>();
        public WordDictionary()
        {
            TextAsset source = Resources.Load<TextAsset>("PCM/WordBoard/KoreanHeadwords");
            string[] words = source.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string word in words)
            {
                if (!_words.Contains(word))
                    _words.Add(word);
            }
        }
        public bool IsValidWord(string word) => _words.Contains(word);
    }
}
