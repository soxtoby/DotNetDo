namespace DotNetDo.Cli;

/// <summary>Shows a <see cref="TaskPicker"/> on the console and reads keys until a task is picked or the list is cancelled.</summary>
static class TaskPickerPrompt
{
    public static bool IsAvailable => Do.IsInteractiveLocalBuild && CanPositionCursor;

    public static TaskDefinition? Pick(IReadOnlyList<TaskDefinition> tasks)
    {
        var screen = new Screen();
        var picker = new TaskPicker(tasks);
        screen.Draw(picker);

        while (picker.Outcome == TaskPickerOutcome.Pending)
        {
            picker = picker.Handle(Console.ReadKey(intercept: true));
            screen.Draw(picker);
        }

        screen.Erase();
        return picker.Outcome == TaskPickerOutcome.Picked ? picker.SelectedTask : null;
    }

    // Unix terminals without cursor addressing, such as an editor's shell buffer, ignore cursor
    // positioning, so every redraw would print the whole list again below the previous one.
    static bool CanPositionCursor =>
        OperatingSystem.IsWindows()
        || Environment.GetEnvironmentVariable("TERM") is not (null or "" or "dumb");

    /// <summary>The block of console rows the picker redraws in place.</summary>
    sealed class Screen
    {
        // Writing to the last column wraps onto the next row in some consoles, and filling the last
        // row scrolls the window, either of which would move the block away from where it's redrawn.
        readonly int _widthChars = Math.Max(1, Console.WindowWidth - 1);
        readonly int _maxRows = Console.WindowHeight - 1;
        readonly bool _useColor = Environment.GetEnvironmentVariable("NO_COLOR").IsNullOrEmpty();

        int _rowCount;
        int _topRow;

        public void Draw(TaskPicker picker)
        {
            var lines = picker.Render(_maxRows);
            var prompt = lines[^1];

            WriteRows(lines);
            Console.CursorLeft = Math.Min(prompt.Text.Length, _widthChars);
        }

        public void Erase()
        {
            WriteRows([.. Enumerable.Repeat(new TaskPickerLine(""), _rowCount)]);
            Console.SetCursorPosition(0, _topRow);
        }

        void WriteRows(IReadOnlyList<TaskPickerLine> lines)
        {
            if (_rowCount > 0)
                Console.SetCursorPosition(0, _topRow);

            foreach (var (line, index) in lines.Select((line, index) => (line, index)))
            {
                if (index > 0)
                    Console.WriteLine();
                WriteRow(line);
            }

            // The first draw may have scrolled the window, so the top row is only known afterward.
            _rowCount = lines.Count;
            _topRow = Console.CursorTop - (_rowCount - 1);
        }

        void WriteRow(TaskPickerLine line)
        {
            // Padding to the full width overwrites whatever the row showed before.
            var text = line.Text.Length > _widthChars ? line.Text[.._widthChars] : line.Text.PadRight(_widthChars);

            if (line.IsSelected && _useColor)
                Console.ForegroundColor = ConsoleColor.Cyan;
            Console.Write(text);
            Console.ResetColor();
        }
    }
}
