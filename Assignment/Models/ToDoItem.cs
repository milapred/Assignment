using System;

namespace Assignment.Models
{
    public class ToDoItem
    {
        public const int HighestPriority = 1;
        public const int LowestPriority = 3;

        public ToDoItem(string name, int priority)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Name is required.", nameof(name));
            if (!IsValidPriority(priority))
                throw new ArgumentOutOfRangeException(nameof(priority), priority,
                    $"Priority must be between {HighestPriority} and {LowestPriority}.");

            Name = name.Trim();
            Priority = priority;
        }

        public string Name { get; }

        // Prioriteti: 1 = najvisi, 2 = srednji, 3 = najnizi
        public int Priority { get; }

        public static bool IsValidPriority(int priority) =>
            priority >= HighestPriority && priority <= LowestPriority;

        public override string ToString() => $"{Name} (P{Priority})";
    }
}
