using System;

namespace RyfylkiBuildables.Common
{
    /// <summary>
    /// A question to another mod whose answer may lead back to the same question. That would never end, and the game would close
    /// without any message.
    /// </summary>
    internal sealed class GuardedQuestion
    {
        private readonly Func<bool> _question;

        public GuardedQuestion(Func<bool> question)
        {
            _question = question;
        }

        /// <summary>True until the other mod has answered.</summary>
        public bool IsAsking { get; private set; }

        /// <summary>False when it is asked again before the first answer has come.</summary>
        public bool Ask()
        {
            if (IsAsking)
            {
                return false;
            }

            IsAsking = true;
            try
            {
                return _question();
            }
            finally
            {
                IsAsking = false;
            }
        }
    }
}
