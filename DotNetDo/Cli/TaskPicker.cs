namespace DotNetDo.Cli;

/// <summary>
/// The state of the interactive task list. Key handling and rendering are pure;
/// <see cref="TaskPickerPrompt"/> owns the console.
/// </summary>
sealed record TaskPicker(IReadOnlyList<TaskDefinition> Tasks)
{
    const string Prompt = "Up/Down or number to choose, Enter to run, Esc to cancel: ";
    const int HeadingAndPromptRows = 2;

    public int SelectedIndex { get; init; }

    /// <summary>The task number typed so far, or 0 when none has been typed.</summary>
    public int TypedNumber { get; init; }

    public TaskPickerOutcome Outcome { get; init; }

    public TaskDefinition SelectedTask => Tasks[SelectedIndex];

    public TaskPicker Handle(ConsoleKeyInfo key) =>
        key.Key switch
        {
            ConsoleKey.UpArrow => MoveTo((SelectedIndex + Tasks.Count - 1) % Tasks.Count),
            ConsoleKey.DownArrow => MoveTo((SelectedIndex + 1) % Tasks.Count),
            ConsoleKey.Home => MoveTo(0),
            ConsoleKey.End => MoveTo(Tasks.Count - 1),
            ConsoleKey.Backspace => TypeNumber(TypedNumber / 10),
            ConsoleKey.Enter => this with { Outcome = TaskPickerOutcome.Picked },
            ConsoleKey.Escape => this with { Outcome = TaskPickerOutcome.Cancelled },
            // Matching the character rather than the key also accepts the number pad.
            _ when char.IsAsciiDigit(key.KeyChar) => TypeNumber(TypedNumber * 10 + (key.KeyChar - '0')),
            _ => this
        };

    /// <summary>Lays out the heading, as many task rows as fit in <paramref name="maxRows"/>, and the prompt.</summary>
    public IReadOnlyList<TaskPickerLine> Render(int maxRows)
    {
        var visibleCount = Math.Clamp(maxRows - HeadingAndPromptRows, 1, Tasks.Count);
        var firstVisibleIndex = Math.Clamp(SelectedIndex - visibleCount / 2, 0, Tasks.Count - visibleCount);
        var heading = visibleCount == Tasks.Count
            ? "Tasks:"
            : $"Tasks ({firstVisibleIndex + 1}-{firstVisibleIndex + visibleCount} of {Tasks.Count}):";

        return
        [
            new(heading),
            .. Enumerable.Range(firstVisibleIndex, visibleCount).Select(RenderTask),
            new(Prompt + (TypedNumber == 0 ? "" : TypedNumber))
        ];
    }

    TaskPicker MoveTo(int index) => this with { SelectedIndex = index, TypedNumber = 0 };

    TaskPicker TypeNumber(int taskNumber) =>
        taskNumber switch
        {
            0 => this with { TypedNumber = 0 },
            _ when taskNumber > Tasks.Count => this,
            _ => this with
                {
                    SelectedIndex = taskNumber - 1,
                    TypedNumber = taskNumber,
                    // A number that could still be the start of a longer one waits for Enter or another digit.
                    Outcome = taskNumber * 10 > Tasks.Count ? TaskPickerOutcome.Picked : TaskPickerOutcome.Pending
                }
        };

    TaskPickerLine RenderTask(int index)
    {
        var task = Tasks[index];
        var isSelected = index == SelectedIndex;
        var taskNumber = (index + 1).ToString().PadLeft(Tasks.Count.ToString().Length);
        var taskName = task.Name.PadRight(Tasks.Max(candidate => candidate.Name.Length));

        return new($"{(isSelected ? '>' : ' ')} {taskNumber}. {taskName}  {task.Description}".TrimEnd(), isSelected);
    }
}

enum TaskPickerOutcome
{
    Pending,
    Picked,
    Cancelled
}

sealed record TaskPickerLine(string Text, bool IsSelected = false);
