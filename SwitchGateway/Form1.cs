using System.Management;
using System.Net.NetworkInformation;

namespace SwitchGateway
{
    public partial class Form1 : Form
    {
        private void SetDefaultGateway(NetworkInterface adapter, string gatewayIp)
        {
            try
            {
                ManagementClass mc = new ManagementClass("Win32_NetworkAdapterConfiguration");
                ManagementObjectCollection moc = mc.GetInstances();

                foreach (ManagementObject mo in moc)
                {
                    // Match the adapter by its description
                    if (mo["Description"] != null && mo["Description"].ToString() == adapter.Description)
                    {
                        if ((bool)mo["IPEnabled"])
                        {
                            // Get current IP address and Subnet Mask
                            string[] ipAddresses = (string[])mo["IPAddress"];
                            string[] subnets = (string[])mo["IPSubnet"];

                            if (ipAddresses == null || ipAddresses.Length == 0 || subnets == null || subnets.Length == 0)
                            {
                                MessageBox.Show($"Cannot set gateway for '{adapter.Description}'. Adapter does not have a static IP configuration. Please configure a static IP first or use 'Revert to DHCP'.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                return;
                            }

                            ManagementBaseObject newGateway = mo.GetMethodParameters("SetGateways");
                            newGateway["DefaultIPGateway"] = new string[] { gatewayIp };

                            // Set the IP and Subnet mask along with the new gateway
                            ManagementBaseObject newIP = mo.GetMethodParameters("EnableStatic");
                            newIP["IPAddress"] = ipAddresses;
                            newIP["SubnetMask"] = subnets;

                            // Invoke EnableStatic first to ensure IP/Subnet are set, then SetGateways
                            // Note: SetGateways can also be called directly if IP/Subnet are already static
                            // However, combining them in one call to EnableStatic is often more reliable for initial setup.
                            // If adapter is already static, SetGateways is sufficient.
                            // For simplicity, we'll try to set both via EnableStatic if IP is already static.
                            // If you want to ONLY change gateway, ensure IP and Subnet are correctly passed.

                            // In this example, we assume we are only changing the gateway for an already static IP.
                            // If the adapter is DHCP, this will fail.
                            // A more robust solution would check if DHCP is enabled and prompt the user.

                            // Let's use SetGateways directly if we just want to change the gateway for an existing static IP.
                            // If ipAddresses and subnets are not null, it means it's likely static.
                            // If they are null, it's DHCP.

                            ManagementBaseObject result = mo.InvokeMethod("SetGateways", newGateway, null);
                            uint returnValue = (uint)result["ReturnValue"];

                            if (returnValue != 0)
                            {
                                MessageBox.Show($"Failed to set default gateway for '{adapter.Description}'. Error code: {returnValue}. Make sure the adapter has a static IP configuration.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }
                        }
                        else
                        {
                            MessageBox.Show($"Cannot set gateway for '{adapter.Description}'. Adapter is not IP enabled.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                        return; // Found the adapter, exit loop
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred: {ex.Message}\n\nEnsure the application is running as administrator.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RevertToDhcp(NetworkInterface adapter)
        {
            try
            {
                var mc = new ManagementClass("Win32_NetworkAdapterConfiguration");
                ManagementObjectCollection moc = mc.GetInstances();

                foreach (ManagementObject mo in moc)
                {
                    if (mo["Description"] != null && mo["Description"].ToString() == adapter.Description)
                    {
                        if ((bool)mo["IPEnabled"])
                        {
                            ManagementBaseObject result = mo.InvokeMethod("EnableDHCP", null, null);
                            uint returnValue = (uint)result["ReturnValue"];

                            if (returnValue != 0)
                            {
                                MessageBox.Show($"Failed to revert '{adapter.Description}' to DHCP. Error code: {returnValue}.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }
                        }
                        else
                        {
                            MessageBox.Show($"Cannot revert '{adapter.Description}' to DHCP. Adapter is not IP enabled.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                        return; // Found the adapter, exit loop
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred: {ex.Message}\n\nEnsure the application is running as administrator.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
