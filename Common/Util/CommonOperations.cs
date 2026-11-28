namespace DotNETworkTool.Common.Util
{
    public static class CommonOperations
    {
        public static List<string> LoadListFromFile(string filename, IConsoleOutput output)
        {
            try
            {
                return File.ReadAllLines(filename).Select(line => line.Trim()).ToList();
            }
            catch (Exception ex)
            {
                output.Error($"Could not read {filename}", ex);
                return new List<string>();
            }
        }
    }
}
