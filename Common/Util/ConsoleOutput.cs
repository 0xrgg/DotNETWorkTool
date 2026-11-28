namespace DotNETworkTool.Common.Util
{
    /// <summary>
    /// All console input and output for the tool. Inject this rather than calling Console directly, so output
    /// stays consistent and thread-safe and can be swapped out (e.g. for tests).
    /// </summary>
    public interface IConsoleOutput
    {
        /// <summary>True when started with -v / --verbose; Debug output is only shown then.</summary>
        bool Verbose { get; }

        /// <summary>Per-probe / diagnostic detail. Only shown in verbose mode.</summary>
        void Debug(string message);

        /// <summary>General progress ("Loading config...", "Scanning 254 addresses...").</summary>
        void Info(string message);

        /// <summary>A positive result ("Found host ...", "port open").</summary>
        void Success(string message);

        /// <summary>Something was skipped or degraded but the tool carries on. Written to stderr.</summary>
        void Warning(string message);

        /// <summary>Something failed. Written to stderr; the exception's stack trace is added in verbose mode.</summary>
        void Error(string message, Exception? exception = null);

        /// <summary>A question or instruction for the user.</summary>
        void Prompt(string message);

        /// <summary>Raw line, for tables and separators.</summary>
        void WriteLine(string text = "", ConsoleColor? colour = null);

        void Clear();

        /// <summary>Reads one key press. With piped input, reads a line and uses its first character.</summary>
        ConsoleKey ReadKey();

        /// <summary>Reads a line. Throws EndOfStreamException if input has closed.</summary>
        string ReadLine();
    }

    public sealed class ConsoleOutput : IConsoleOutput
    {
        // One lock for stdout and stderr: colour + write + reset must happen together, or concurrent
        // writers (the scanners run up to 128 lookups at once) swap colours and interleave lines.
        private readonly object _lock = new();

        private readonly bool _colourOut;
        private readonly bool _colourErr;

        public ConsoleOutput(bool verbose)
        {
            Verbose = verbose;

            // https://no-color.org - also skip colour when output goes to a file or pipe.
            var noColour = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("NO_COLOR"));
            _colourOut = !noColour && !Console.IsOutputRedirected;
            _colourErr = !noColour && !Console.IsErrorRedirected;
        }

        public bool Verbose { get; }

        public void Debug(string message)
        {
            if (Verbose)
                Write(Console.Out, _colourOut, ConsoleColor.DarkGray, $"[debug] {message}");
        }

        public void Info(string message) => Write(Console.Out, _colourOut, ConsoleColor.Gray, message);

        public void Success(string message) => Write(Console.Out, _colourOut, ConsoleColor.Green, message);

        public void Warning(string message) => Write(Console.Error, _colourErr, ConsoleColor.DarkYellow, $"Warning: {message}");

        public void Error(string message, Exception? exception = null)
        {
            var text = exception is null ? message : $"{message}: {exception.Message}";

            lock (_lock)
            {
                Write(Console.Error, _colourErr, ConsoleColor.Red, $"Error: {text}");

                if (exception is not null && Verbose)
                    Write(Console.Error, _colourErr, ConsoleColor.DarkGray, exception.ToString());
            }
        }

        public void Prompt(string message) => Write(Console.Out, _colourOut, ConsoleColor.Yellow, message);

        public void WriteLine(string text = "", ConsoleColor? colour = null)
        {
            if (colour is null)
                Write(Console.Out, false, default, text);
            else
                Write(Console.Out, _colourOut, colour.Value, text);
        }

        public void Clear()
        {
            if (Console.IsOutputRedirected)
                return;

            lock (_lock)
            {
                try
                {
                    Console.Clear();
                }
                catch (IOException)
                {
                    // No real console attached (some IDE consoles) - nothing to clear.
                }
            }
        }

        public ConsoleKey ReadKey()
        {
            if (!Console.IsInputRedirected)
                return Console.ReadKey(intercept: true).Key;

            // Piped input (scripts, tests): one answer per line. End of input counts as Escape so menus exit.
            var line = Console.In.ReadLine();
            if (line is null)
                return ConsoleKey.Escape;

            var trimmed = line.Trim();
            if (trimmed.Length == 0)
                return ConsoleKey.Enter;

            var c = char.ToUpperInvariant(trimmed[0]);
            return c is (>= 'A' and <= 'Z') or (>= '0' and <= '9') ? (ConsoleKey)c : ConsoleKey.NoName;
        }

        public string ReadLine()
        {
            return Console.In.ReadLine() ?? throw new EndOfStreamException("Input closed while waiting for an answer.");
        }

        private void Write(TextWriter writer, bool useColour, ConsoleColor colour, string text)
        {
            lock (_lock)
            {
                if (!useColour)
                {
                    writer.WriteLine(text);
                    return;
                }

                Console.ForegroundColor = colour;
                writer.WriteLine(text);
                Console.ResetColor();
            }
        }
    }
}
