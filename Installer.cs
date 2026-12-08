using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

internal sealed class InstallerForm : Form
{
    private readonly Button action;
    private readonly Label status;
    private bool installed;
    private readonly string installDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "Local", "Programs", "Runas Calculator");
    private readonly string programsDir = Environment.GetFolderPath(Environment.SpecialFolder.Programs);

    private InstallerForm()
    {
        Text = "Instalar Rún"; StartPosition = FormStartPosition.CenterScreen; FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false; ClientSize = new Size(480, 300); BackColor = Color.FromArgb(17, 30, 37); ForeColor = Color.FromArgb(244, 236, 215);
        Font = new Font("Segoe UI", 10F);
        Panel top = new Panel(); top.SetBounds(0, 0, 480, 10); top.BackColor = Color.FromArgb(194, 139, 72); Controls.Add(top);
        Label title = new Label(); title.SetBounds(32, 34, 420, 42); title.Text = "RÚN  ·  CALCULADORA NÓRDICA"; title.Font = new Font("Georgia", 17F, FontStyle.Bold); title.ForeColor = Color.FromArgb(239, 204, 139); Controls.Add(title);
        Label subtitle = new Label(); subtitle.SetBounds(34, 88, 410, 48); subtitle.Text = "Uma calculadora de inspiração viking, pronta para sua jornada."; subtitle.ForeColor = Color.FromArgb(177, 192, 187); Controls.Add(subtitle);
        Label path = new Label(); path.SetBounds(34, 145, 410, 42); path.Text = "Será instalada em sua pasta pessoal, sem pedir acesso de administrador:\r\n" + installDir; path.Font = new Font("Segoe UI", 8.5F); path.ForeColor = Color.FromArgb(143, 164, 165); Controls.Add(path);
        status = new Label(); status.SetBounds(34, 196, 410, 22); status.Text = "Inclui atalho no menu Iniciar e arquivo para desinstalar."; status.Font = new Font("Segoe UI", 8.5F); status.ForeColor = Color.FromArgb(143, 164, 165); Controls.Add(status);
        action = new Button(); action.SetBounds(286, 235, 158, 42); action.Text = "Instalar Rún"; action.Font = new Font("Segoe UI", 10F, FontStyle.Bold); action.BackColor = Color.FromArgb(169, 112, 55); action.ForeColor = Color.White; action.FlatStyle = FlatStyle.Flat; action.FlatAppearance.BorderSize = 0; action.Click += delegate { if (installed) { Process.Start(Path.Combine(installDir, "Calculadora.exe")); Close(); } else Install(false); }; Controls.Add(action);
        Button cancel = new Button(); cancel.SetBounds(176, 235, 98, 42); cancel.Text = "Fechar"; cancel.BackColor = Color.FromArgb(42, 62, 68); cancel.ForeColor = Color.FromArgb(239, 236, 222); cancel.FlatStyle = FlatStyle.Flat; cancel.FlatAppearance.BorderSize = 0; cancel.Click += delegate { Close(); }; Controls.Add(cancel);
    }

    private void Install(bool quiet)
    {
        try
        {
            action.Enabled = false; status.Text = "Instalando arquivos…"; Application.DoEvents();
            Directory.CreateDirectory(installDir);
            string archive = Path.Combine(Path.GetTempPath(), "runas-payload-" + Guid.NewGuid().ToString("N") + ".zip");
            string staging = Path.Combine(Path.GetTempPath(), "runas-payload-extract-" + Guid.NewGuid().ToString("N"));
            try
            {
                using (Stream input = Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"))
                {
                    if (input == null) throw new InvalidOperationException("Pacote de instalação não encontrado.");
                    using (FileStream output = File.Create(archive)) input.CopyTo(output);
                }
                Directory.CreateDirectory(staging);
                ZipFile.ExtractToDirectory(archive, staging);
                foreach (string file in Directory.GetFiles(staging))
                    File.Copy(file, Path.Combine(installDir, Path.GetFileName(file)), true);
            }
            finally
            {
                try { if (File.Exists(archive)) File.Delete(archive); } catch { }
                try { if (Directory.Exists(staging)) Directory.Delete(staging, true); } catch { }
            }
            string uninstall = Path.Combine(installDir, "Desinstalar.exe");
            File.Copy(Application.ExecutablePath, uninstall, true);
            string oldShortcut = Path.Combine(programsDir, "Calculadora.lnk");
            if (File.Exists(oldShortcut)) File.Delete(oldShortcut);
            CreateShortcut(Path.Combine(programsDir, "Rún Calculadora.lnk"), Path.Combine(installDir, "Calculadora.exe"));
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\RunasCalculator"))
                {
                    key.SetValue("DisplayName", "Rún — Calculadora Nórdica");
                    key.SetValue("DisplayVersion", Calculadora.AppBuildInfo.CurrentVersion);
                    key.SetValue("Publisher", "Rún Apps");
                    key.SetValue("InstallLocation", installDir);
                    key.SetValue("DisplayIcon", Path.Combine(installDir, "Calculadora.exe"));
                    key.SetValue("UninstallString", "\"" + uninstall + "\" /uninstall");
                }
            }
            catch { }
            if (quiet) { Environment.ExitCode = 0; return; }
            status.Text = "Instalação concluída. Rún está no menu Iniciar."; action.Text = "Abrir Rún"; action.Enabled = true; installed = true;
        }
        catch (Exception ex) { try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "runas-installer-error.txt"), ex.ToString()); } catch { } action.Enabled = true; if (quiet) { Environment.ExitCode = 1; return; } MessageBox.Show(this, "Não foi possível concluir a instalação.\r\n\r\n" + ex.Message, "Instalação", MessageBoxButtons.OK, MessageBoxIcon.Error); status.Text = "A instalação não foi concluída."; }
    }

    private static void CreateShortcut(string linkPath, string target)
    {
        Type shellType = Type.GetTypeFromProgID("WScript.Shell");
        dynamic shell = Activator.CreateInstance(shellType);
        dynamic link = shell.CreateShortcut(linkPath);
        link.TargetPath = target; link.WorkingDirectory = Path.GetDirectoryName(target); link.Description = "Rún — Calculadora Nórdica"; link.IconLocation = target + ",0"; link.Save();
    }

    private static void Uninstall()
    {
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "Local", "Programs", "Runas Calculator");
        string startShortcut = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Rún Calculadora.lnk");
        try { if (File.Exists(startShortcut)) File.Delete(startShortcut); } catch { }
        try { Registry.CurrentUser.DeleteSubKeyTree("Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\RunasCalculator", false); } catch { }
        string command = "/c ping 127.0.0.1 -n 3 > nul & rmdir /s /q \"" + dir + "\"";
        Process.Start(new ProcessStartInfo("cmd.exe", command) { CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden, UseShellExecute = false });
        MessageBox.Show("Rún foi removida do menu Iniciar e será desinstalada.", "Desinstalar Rún", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    [STAThread]
    private static void Main(string[] args)
    {
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        if (args.Length > 0 && args[0].Equals("/uninstall", StringComparison.OrdinalIgnoreCase)) { Uninstall(); return; }
        if (args.Length > 0 && args[0].Equals("/update", StringComparison.OrdinalIgnoreCase))
        {
            ApplyDownloadedUpdate(args);
            return;
        }
        InstallerForm installer = new InstallerForm();
        if (args.Length > 0 && args[0].Equals("/install", StringComparison.OrdinalIgnoreCase)) { installer.Install(true); return; }
        Application.Run(installer);
    }

    private static void ApplyDownloadedUpdate(string[] args)
    {
        int processId;
        if (args.Length < 2 || !Int32.TryParse(args[1], out processId))
        {
            MessageBox.Show("Não foi possível identificar a calculadora aberta. Abra o instalador novamente.", "Atualização da Rún", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            using (Process previous = Process.GetProcessById(processId))
                if (!previous.WaitForExit(30000))
                {
                    MessageBox.Show("A calculadora ainda está fechando. Tente a atualização novamente em instantes.", "Atualização da Rún", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
        }
        catch (ArgumentException) { }
        catch (InvalidOperationException) { }

        InstallerForm installer = new InstallerForm();
        installer.Install(true);
        if (Environment.ExitCode == 0)
        {
            try
            {
                Process.Start(new ProcessStartInfo(Path.Combine(installer.installDir, "Calculadora.exe")) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show("A atualização foi instalada. Abra Rún pelo menu Iniciar.\r\n\r\n" + ex.Message, "Atualização da Rún", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        else
        {
            MessageBox.Show("Não foi possível concluir a atualização. A instalação anterior foi mantida. Tente executar o instalador manualmente.", "Atualização da Rún", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}

