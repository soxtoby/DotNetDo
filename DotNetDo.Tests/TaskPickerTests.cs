using DotNetDo.Cli;
using Xunit;

namespace DotNetDo.Tests;

public sealed class TaskPickerTests
{
    [Theory]
    [InlineData(0, ConsoleKey.DownArrow, 1)]
    [InlineData(2, ConsoleKey.DownArrow, 0)]
    [InlineData(1, ConsoleKey.UpArrow, 0)]
    [InlineData(0, ConsoleKey.UpArrow, 2)]
    [InlineData(1, ConsoleKey.Home, 0)]
    [InlineData(1, ConsoleKey.End, 2)]
    public void Handle_navigation_key_moves_the_selection_and_wraps_at_the_ends(int selectedIndex, ConsoleKey key, int expectedIndex)
    {
        var sut = Picker(taskCount: 3) with { SelectedIndex = selectedIndex };

        var result = sut.Handle(Key(key));

        Assert.Equal(expectedIndex, result.SelectedIndex);
        Assert.Equal(TaskPickerOutcome.Pending, result.Outcome);
    }

    [Fact]
    public void Handle_enter_picks_the_selected_task()
    {
        var sut = Picker(taskCount: 3) with { SelectedIndex = 1 };

        var result = sut.Handle(Key(ConsoleKey.Enter));

        Assert.Equal(TaskPickerOutcome.Picked, result.Outcome);
        Assert.Equal("task2", result.SelectedTask.Name);
    }

    [Fact]
    public void Handle_escape_cancels()
    {
        var sut = Picker(taskCount: 3);

        var result = sut.Handle(Key(ConsoleKey.Escape));

        Assert.Equal(TaskPickerOutcome.Cancelled, result.Outcome);
    }

    [Theory]
    [InlineData(ConsoleKey.D3)]
    [InlineData(ConsoleKey.NumPad3)]
    public void Handle_number_that_no_longer_number_starts_with_picks_that_task(ConsoleKey key)
    {
        var sut = Picker(taskCount: 12);

        var result = sut.Handle(Key(key, '3'));

        Assert.Equal(TaskPickerOutcome.Picked, result.Outcome);
        Assert.Equal("task3", result.SelectedTask.Name);
    }

    [Fact]
    public void Handle_number_that_a_longer_number_starts_with_selects_that_task_and_waits()
    {
        var sut = Picker(taskCount: 12);

        var result = sut.Handle(Key(ConsoleKey.D1, '1'));

        Assert.Equal(TaskPickerOutcome.Pending, result.Outcome);
        Assert.Equal("task1", result.SelectedTask.Name);
    }

    [Fact]
    public void Handle_second_digit_picks_the_two_digit_task()
    {
        var sut = Picker(taskCount: 12).Handle(Key(ConsoleKey.D1, '1'));

        var result = sut.Handle(Key(ConsoleKey.D2, '2'));

        Assert.Equal(TaskPickerOutcome.Picked, result.Outcome);
        Assert.Equal("task12", result.SelectedTask.Name);
    }

    [Theory]
    [InlineData('0')]
    [InlineData('4')]
    public void Handle_number_without_a_task_is_ignored(char digit)
    {
        var sut = Picker(taskCount: 3) with { SelectedIndex = 1 };

        var result = sut.Handle(Key(ConsoleKey.D0, digit));

        Assert.Equal(sut, result);
    }

    [Fact]
    public void Handle_digit_that_would_number_a_missing_task_keeps_the_typed_number()
    {
        var sut = Picker(taskCount: 12).Handle(Key(ConsoleKey.D1, '1'));

        var result = sut.Handle(Key(ConsoleKey.D5, '5'));

        Assert.Equal(sut, result);
    }

    [Fact]
    public void Handle_backspace_removes_the_last_typed_digit()
    {
        var sut = Picker(taskCount: 12).Handle(Key(ConsoleKey.D1, '1'));

        var result = sut.Handle(Key(ConsoleKey.Backspace));

        Assert.Equal(0, result.TypedNumber);
        Assert.Equal(TaskPickerOutcome.Pending, result.Outcome);
    }

    [Fact]
    public void Render_tasks_that_fit_shows_numbered_tasks_with_the_selection_marked()
    {
        var sut = new TaskPicker([new("build", "Build the solution"), new("ci", null), new("test", "Run the tests")]) with { SelectedIndex = 1 };

        var result = sut.Render(maxRows: 20);

        Assert.Equal(
            [
                new("Tasks:"),
                new("  1. build  Build the solution"),
                new("> 2. ci", IsSelected: true),
                new("  3. test   Run the tests"),
                new TaskPickerLine("Up/Down or number to choose, Enter to run, Esc to cancel: ")
            ],
            result);
    }

    [Fact]
    public void Render_typed_number_shows_it_after_the_prompt()
    {
        var sut = Picker(taskCount: 12).Handle(Key(ConsoleKey.D1, '1'));

        var result = sut.Render(maxRows: 20);

        Assert.EndsWith("Esc to cancel: 1", result[^1].Text);
    }

    [Theory]
    [InlineData(0, "Tasks (1-3 of 12):", " 1.", " 3.")]
    [InlineData(6, "Tasks (6-8 of 12):", " 6.", " 8.")]
    [InlineData(11, "Tasks (10-12 of 12):", "10.", "12.")]
    public void Render_more_tasks_than_rows_shows_the_tasks_around_the_selection(int selectedIndex, string expectedHeading, string expectedFirstNumber, string expectedLastNumber)
    {
        var sut = Picker(taskCount: 12) with { SelectedIndex = selectedIndex };

        var result = sut.Render(maxRows: 5);

        Assert.Equal(5, result.Count);
        Assert.Equal(expectedHeading, result[0].Text);
        Assert.Contains(expectedFirstNumber, result[1].Text);
        Assert.Contains(expectedLastNumber, result[3].Text);
        Assert.Single(result, line => line.IsSelected);
    }

    static TaskPicker Picker(int taskCount) =>
        new([.. Enumerable.Range(1, taskCount).Select(taskNumber => new TaskDefinition($"task{taskNumber}", null))]);

    static ConsoleKeyInfo Key(ConsoleKey key, char keyChar = '\0') =>
        new(keyChar, key, shift: false, alt: false, control: false);
}
