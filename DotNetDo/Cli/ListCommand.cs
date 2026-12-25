namespace DotNetDo.Cli;

static class ListCommand
{
    public static async Task<int> Run()
    {
        var tasks = TaskCatalog.Load().Tasks.ToArray();
        var pickedTask = tasks.Length > 0 && TaskPickerPrompt.IsAvailable
            ? TaskPickerPrompt.Pick(tasks)
            : null;

        if (pickedTask is null)
        {
            WriteTasks(tasks);
            return 0;
        }
        else
        {
            Console.WriteLine($"./do {pickedTask.Name}");
            return await RunCommand.RunTask(pickedTask.Name, []);
        }
    }

    static void WriteTasks(TaskDefinition[] tasks)
    {
        Console.WriteLine("Usage: ./do <task> [args...]");
        Console.WriteLine();
        Console.WriteLine("Tasks:");
        var nameWidth = tasks.Select(task => task.Name.Length).DefaultIfEmpty().Max();
        foreach (var task in tasks)
            Console.WriteLine(task.Description is null
                ? $"  {task.Name}"
                : $"  {task.Name.PadRight(nameWidth)}  {task.Description}");
    }
}
