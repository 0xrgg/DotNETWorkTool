This program will scan your system for network interfaces and prompt a user to select which one to scan. There are no installation requirements except for being able to build the project. Windows users may need admin privileges for the underlying SendARP call to iphlpapi.dll (this isn't documented anywhere I can find)

Based on the subnet mask, the network scan will run the whole range with the option to save the results (hosts plus any open ports found) to a JSON file. By default this is written to {build output directory}/Logs/NetworkScan_{yyyyMMdd_HHmmss}.json and is updated after each port scan.

Run with -v or --verbose to show per-host and per-port probe messages (Debug level logging).

Following the network scan, the user can select a host and scan the ports listed in the provided text file (this file can be added to based on user requirements).

Both the network and port scanning are multithreaded optimizing the process.

Supplicant files - MacList.txt and PortList.txt providing contextual information.  \
Both MacList and PortList are in the format of "00-00-00|Example" (OUI|Vendor) and "1234|Example" (Port#|Service Info) for ports.

Config file should be created on run as filepath/Common/Config/config.ini.

LOG_FILE_PATH - Where to write the results. A path with a file extension is used as the file name; otherwise it is treated as a directory and a timestamped file name is generated. Leave blank for the default \
MAC_LIST_PATH - Location of the destination for the list of MAC addresses and vendors \
PORT_LIST_PATH - Location of the common ports list \
FULL_PORT_SCAN - This will enable full scanning from the list of ports or the list found in the CUSTOM_PORTS setting. Must be true or false \
CUSTOM_PORTS - A space or comma separated list of integers eg. 1 2 80 8008 \
CUSTOM_IP_ADDRESSES - A space or comma separated list of IP addresses

Pre-requisites/installation instructions \
- For Linux when cloning you will need the dotnet runtime and sdk (9.0). Build the project in the root directory.

Disclaimer \
Do not use this tool on any unauthorized networks. It is intended for discovery and network auditing.

To do:  \
[x] Save log files  \
[-] Custom config  \
[-] Host specific tools (check for open ports etc)  \
[ ] Refactor config to JSON \
[ ] Enhance scanning tools   \
[ ] ?	

Credit to giuliocomi on Github for his example of the arpscanner class (https://github.com/giuliocomi/arp-scanner)
