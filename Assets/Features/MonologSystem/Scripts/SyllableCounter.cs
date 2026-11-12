namespace Features.MonologSystem
{
    public static class SyllableCounter
    {
        public static int CountSyllables(string word)
        {
            if (string.IsNullOrEmpty(word))
                return 1;

            word = word.ToLowerInvariant().Trim();
            if (word.Length == 0)
                return 1;

            int count = 0;
            bool previousWasVowel = false;

            for (int i = 0; i < word.Length; i++)
            {
                bool isVowel = IsVowel(word[i]);
                if (isVowel && !previousWasVowel)
                    count++;
                previousWasVowel = isVowel;
            }

            // Trailing silent 'e'
            if (word.Length > 2 && word[word.Length - 1] == 'e' && !IsVowel(word[word.Length - 2]))
                count--;

            return count < 1 ? 1 : count;
        }

        private static bool IsVowel(char c) =>
            c == 'a' || c == 'e' || c == 'i' || c == 'o' || c == 'u' || c == 'y';
    }
}
