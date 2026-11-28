namespace DotNETworkTool.Common.NetworkModels
{
    public class PortInfo
    {
        public int PortNum { get; set; }
        public string PortName { get; set; } = string.Empty;

        public PortInfo()
        {
        }

        public PortInfo(string portName, string portNum)
        {
            this.PortName = portName;
            this.PortNum = int.Parse(portNum);
        }
    }
}
