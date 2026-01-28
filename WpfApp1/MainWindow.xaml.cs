using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Management;

namespace ProjektWPF
{
    public partial class MainWindow : Window
    {
        private Komputer mojPC = new Komputer();
        private DispatcherTimer timer = new DispatcherTimer();

        public MainWindow()
        {
            InitializeComponent();

            timer.Interval = TimeSpan.FromSeconds(2);
            timer.Tick += (s, e) => AktualizujWidok();
            timer.Start();

            AktualizujWidok();
        }

        private void AktualizujWidok()
        {
            mojPC.OdswiezDaneDynamiczne();

            //dane do kontrolek

            CpuUsageText.Text = $"CPU: {mojPC.CpuUzycie}%";
            CpuBar.Value = mojPC.CpuUzycie;
            RamText.Text = $"RAM: {mojPC.RamUzycieMB} MB";
            RamBar.Value = mojPC.RamProcent;

            GpuNameText.Text = mojPC.GpuModel;
            GpuRamText.Text = mojPC.GpuVram;
            BiosText.Text = mojPC.BiosInfo;
            BoardText.Text = mojPC.PlytaGlowna;
            IpText.Text = mojPC.AdresIP;

            PcNameText.Text = $"PC: {mojPC.Nazwa}";
            SystemText.Text = $"OS: {mojPC.System}";
            CpuNameText.Text = $"CPU: {mojPC.CpuModel}";
            UptimeText.Text = $"Uptime: {mojPC.Uptime}";
            Dyski.Text = mojPC.InfoDyskowe;

            StatusInternetu.Fill = mojPC.CzyJestInternet ? System.Windows.Media.Brushes.LightGreen : System.Windows.Media.Brushes.Red;
            StatusText.Text = mojPC.CzyJestInternet ? "ONLINE" : "OFFLINE";
        }

        private void WyswietlDane_Click(object sender, RoutedEventArgs e) => AktualizujWidok();

        private void ZapiszDoPliku_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string sciezka = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "RaportOOP.txt");
                File.WriteAllText(sciezka, mojPC.GenerujRaportTekstowy());
                MessageBox.Show("Zapisano!");
                Process.Start("explorer.exe", Environment.GetFolderPath(Environment.SpecialFolder.Desktop));
            }
            catch (Exception ex) { MessageBox.Show("Błąd: " + ex.Message); }
        }
    }
    public class Komputer
    {
        private PerformanceCounter cpuCounter;
        public string Nazwa { get; private set; }
        public string System { get; private set; }
        public string CpuModel { get; private set; }

        public string GpuModel { get; private set; } = "Szukanie...";
        public string GpuVram { get; private set; } = "";
        public string BiosInfo { get; private set; } = "Szukanie...";
        public string PlytaGlowna { get; private set; } = "Szukanie...";
        public string AdresIP { get; private set; } = "--";

        public float CpuUzycie { get; private set; }
        public double RamUzycieMB { get; private set; }
        public double RamProcent { get; private set; }
        public string Uptime { get; private set; }
        public string InfoDyskowe { get; private set; }
        public bool CzyJestInternet { get; private set; }

        public Komputer()
        {
            cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");

            Nazwa = Environment.MachineName;
            System = Environment.OSVersion.ToString();
            CpuModel = Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER");

            PobierzDaneWMI();
        }

        public void OdswiezDaneDynamiczne()
        {
            try
            {
                CpuUzycie = (float)Math.Round(cpuCounter.NextValue(), 1);

                long memBytes = GC.GetTotalMemory(false);
                RamUzycieMB = Math.Round(memBytes / (1024.0 * 1024.0), 2);
                RamProcent = Math.Min(100, (RamUzycieMB / 1024.0) * 100);

                CzyJestInternet = NetworkInterface.GetIsNetworkAvailable();

                TimeSpan t = TimeSpan.FromMilliseconds(Environment.TickCount64);
                Uptime = $"{t.Days}d {t.Hours}h {t.Minutes}m";

                InfoDyskowe = "";
                foreach (var d in DriveInfo.GetDrives().Where(x => x.IsReady))
                    InfoDyskowe += $"• {d.Name} {d.TotalFreeSpace / (1024 * 1024 * 1024)}GB wolne\n";
            }
            catch { }
        }

        private void PobierzDaneWMI()
        {
            try
            {
                var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_VideoController");
                foreach (ManagementObject obj in searcher.Get())
                {
                    GpuModel = obj["Name"].ToString();
                    if (obj["AdapterRAM"] != null)
                        GpuVram = $"{Convert.ToInt64(obj["AdapterRAM"]) / (1024 * 1024)} MB";
                    break;
                }
                foreach (ManagementObject obj in new ManagementObjectSearcher("SELECT * FROM Win32_BIOS").Get())
                    BiosInfo = $"{obj["Manufacturer"]} (v.{obj["SMBIOSBIOSVersion"]})";
                foreach (ManagementObject obj in new ManagementObjectSearcher("SELECT * FROM Win32_BaseBoard").Get())
                    PlytaGlowna = $"{obj["Product"]}";
                foreach (ManagementObject obj in new ManagementObjectSearcher("SELECT * FROM Win32_NetworkAdapterConfiguration WHERE IPEnabled = True").Get())
                {
                    string[] adresy = (string[])obj["IPAddress"];
                    if (adresy.Length > 0) { AdresIP = adresy[0]; break; }
                }
            }
            catch { GpuModel = "Błąd WMI"; }
        }

        public string GenerujRaportTekstowy()
        {
            return $"RAPORT SYSTEMU\nData: {DateTime.Now}\nCPU: {CpuUzycie}%\nRAM: {RamUzycieMB}MB\nGPU: {GpuModel}\nIP: {AdresIP}\n\n{InfoDyskowe}";
        }
    }

}