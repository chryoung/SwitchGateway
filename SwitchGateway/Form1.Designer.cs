using System;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Windows.Forms;
using System.IO;
using System.Text.Json;

namespace SwitchGateway
{
    public partial class Form1 : Form
    {
        private readonly string configFile = "config.json";

        private class GatewayConfig
        {
            public string[] PredefinedGateways { get; set; }
        }

        private NotifyIcon notifyIcon;
        private ContextMenuStrip contextMenu;
        private string[] predefinedGateways;

        public Form1()
        {
            SetupNotifyIcon();
            LoadPredefinedGateways();
            this.Load += Form1_Load;
        }

        private void LoadPredefinedGateways()
        {
            string configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, configFile);
            if (File.Exists(configPath))
            {
                try
                {
                    var json = File.ReadAllText(configPath);
                    var config = JsonSerializer.Deserialize<GatewayConfig>(json);
                    if (config?.PredefinedGateways != null && config.PredefinedGateways.Length > 0)
                    {
                        predefinedGateways = config.PredefinedGateways;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Failed to read {configFile}: {ex.Message}", "Configuration Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }

            // Fallback or error handling if the setting is missing or empty
            if (predefinedGateways == null || predefinedGateways.Length == 0)
            {
                MessageBox.Show($"No predefined gateways are read. Fallback to default gateways.", "Configuration Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                predefinedGateways = new string[] { "192.168.1.1", "10.0.0.1", "192.168.0.1" }; // Default fallback
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            // Hide the form immediately after loading
            this.WindowState = FormWindowState.Minimized;
            this.ShowInTaskbar = false;
            this.Visible = false;

            // Initial menu population
            PopulateContextMenu();
        }

        private void SetupNotifyIcon()
        {
            notifyIcon = new();
            notifyIcon.Icon = Resources.Network;
            notifyIcon.Text = "Default Gateway Switcher";
            notifyIcon.Visible = true;

            contextMenu = new();
            notifyIcon.ContextMenuStrip = contextMenu;

            // Handle the MouseClick event to ensure the menu shows on left or right click
            notifyIcon.MouseClick += NotifyIcon_MouseClick;
        }

        private void NotifyIcon_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left || e.Button == MouseButtons.Right)
            {
                // Repopulate the menu every time it's clicked to get fresh adapter info
                PopulateContextMenu();
            }
        }

        private bool HasIPv4Properties(NetworkInterface adapter)
        {
            try
            {
                var ipv4 = adapter.GetIPProperties().GetIPv4Properties();
                return ipv4 != null;
            }
            catch
            {
                return false;
            }
        }

        private void PopulateContextMenu()
        {
            contextMenu.Items.Clear();

            var refreshItem = new ToolStripMenuItem("Refresh Adapters");
            refreshItem.Click += (s, e) => PopulateContextMenu(); // Re-populate on refresh click
            contextMenu.Items.Add(refreshItem);
            contextMenu.Items.Add(new ToolStripSeparator());

            var adapters = NetworkInterface.GetAllNetworkInterfaces();
            var foundActiveAdapter = false;

            foreach (var adapter in adapters)
            {
                // Filter for active, operational Ethernet or Wi-Fi adapters with IPv4 support
                if (adapter.OperationalStatus == OperationalStatus.Up &&
                    (adapter.NetworkInterfaceType == NetworkInterfaceType.Ethernet ||
                     adapter.NetworkInterfaceType == NetworkInterfaceType.Wireless80211) &&
                     HasIPv4Properties(adapter))
                {
                    

                    foundActiveAdapter = true;
                    var adapterMenuItem = new ToolStripMenuItem(adapter.Description);
                    contextMenu.Items.Add(adapterMenuItem);

                    // Get current gateway
                    var currentGateway = "N/A";
                    var ipProps = adapter.GetIPProperties();
                    if (ipProps != null && ipProps.GatewayAddresses.Count > 0)
                    {
                        currentGateway = string.Join(", ", ipProps.GatewayAddresses.Select(g => g.Address.ToString()));
                    }
                    adapterMenuItem.DropDownItems.Add($"Current Gateway: {currentGateway}");
                    adapterMenuItem.DropDownItems.Add(new ToolStripSeparator());

                    // Add predefined gateway options
                    foreach (var gatewayIp in predefinedGateways)
                    {
                        var setGatewayItem = new ToolStripMenuItem($"Set Gateway to {gatewayIp}");
                        setGatewayItem.Click += (s, e) => SetDefaultGateway(adapter, gatewayIp);
                        adapterMenuItem.DropDownItems.Add(setGatewayItem);
                    }

                    // Option to revert to DHCP
                    var revertDhcpItem = new ToolStripMenuItem("Revert to DHCP");
                    revertDhcpItem.Click += (s, e) => RevertToDhcp(adapter);
                    adapterMenuItem.DropDownItems.Add(revertDhcpItem);
                }
            }

            if (!foundActiveAdapter)
            {
                contextMenu.Items.Add("No active IPv4 adapters found.");
            }

            contextMenu.Items.Add(new ToolStripSeparator());

            var exitItem = new ToolStripMenuItem("Exit");
            exitItem.Click += ExitApplication;
            contextMenu.Items.Add(exitItem);
        }

        private void ExitApplication(object sender, EventArgs e)
        {
            notifyIcon.Visible = false; // Hide the tray icon before exiting
            Application.Exit();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Ensure the NotifyIcon is disposed when the form closes
            if (notifyIcon != null)
            {
                notifyIcon.Dispose();
            }

            base.OnFormClosing(e);
        }
    }
}
