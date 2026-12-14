using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed class PortableWizard : Form
{
    readonly TextBox path = new TextBox();
    readonly Button browse = new Button();
    readonly Button next = new Button();
    readonly Button cancel = new Button();
    readonly ProgressBar progress = new ProgressBar();
    readonly Label status = new Label();
    bool busy, done;
    string destination;

    internal static int ShowSetup()
    {
        Application.EnableVisualStyles();
        using (var form = new PortableWizard())
        {
            Application.Run(form);
            return form.done ? 0 : 2;
        }
    }

    internal static int Unpack(string target)
    {
        try { Extract(target, null); return 0; }
        catch (Exception error) { Console.Error.WriteLine(error.Message); return 1; }
    }

    static void Extract(string target, IProgress<int> report)
    {
        var full = Path.GetFullPath(target).TrimEnd(Path.DirectorySeparatorChar);
        if (Directory.Exists(full) || File.Exists(full))
            throw new IOException("Ez a mappa már létezik. Adj meg egy új mappanevet.");
        var temp = full + ".partial-" + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(temp);
        using (var input = Assembly.GetExecutingAssembly().GetManifestResourceStream("PortableZip"))
        using (var zip = new ZipArchive(input, ZipArchiveMode.Read))
        {
            int count = 0;
            foreach (var entry in zip.Entries)
            {
                var file = Path.GetFullPath(Path.Combine(temp,entry.FullName));
                if (!file.StartsWith(temp + Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException(entry.FullName);
                if (entry.Name.Length == 0) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                using (var source = entry.Open())
                using (var output = new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    source.CopyTo(output);
                if (report != null) report.Report(++count * 100 / zip.Entries.Count);
            }
        }
        foreach (var name in new[]{"AlaskaLauncher.exe","Launcher.exe","portable.flag"})
            if (!File.Exists(Path.Combine(temp,name))) throw new InvalidDataException(name);
        Directory.Move(temp,full);
    }

    PortableWizard()
    {
        Text = "AlaskaLauncher – Hordozható telepítés";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Font = new Font("Segoe UI", 10);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        ClientSize = new Size(690,360);
        BackColor = Color.White;
        var left = new Panel { Dock = DockStyle.Left, Width=168, BackColor=Color.FromArgb(17,25,48) };
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Logo"))
        using (var img = Image.FromStream(stream))
            left.Controls.Add(new PictureBox { Image=new Bitmap(img), SizeMode=PictureBoxSizeMode.Zoom, Bounds=new Rectangle(16,60,136,136) });
        left.Controls.Add(new Label { Text="ALASKA\nLAUNCHER", ForeColor=Color.White, TextAlign=ContentAlignment.TopCenter,
            Font=new Font("Segoe UI",14,FontStyle.Bold),Bounds=new Rectangle(0,193,168,70) });
        Controls.Add(left);
        Controls.Add(new Label {Text="Az AlaskaLauncher telepítése", Font=new Font("Segoe UI",16,FontStyle.Bold),
            Bounds=new Rectangle(195,28,480,45)});
        Controls.Add(new Label {Text="A hordozható változat a beállításokat és a mentéseket is a program mellett tárolja. Válassz egy új, írható mappát.",
            Bounds=new Rectangle(198,86,458,62)});
        path.SetBounds(198,160,358,30);
        path.Text = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"AlaskaLauncher-Portable");
        browse.SetBounds(564,158,96,30);
        browse.Text = "Tallózás…";
        browse.Click += delegate {
            using (var picker = new FolderBrowserDialog())
                if (picker.ShowDialog(this)==DialogResult.OK)
                    path.Text = Path.Combine(picker.SelectedPath,"AlaskaLauncher-Portable");
        };
        progress.SetBounds(198,212,462,12);
        status.SetBounds(196,236,464,48);
        status.Text = "A folytatáshoz kattints a Telepítés gombra.";
        next.SetBounds(530,300,130,36);
        next.Text="Telepítés";
        next.BackColor=Color.FromArgb(60,82,233);
        next.ForeColor=Color.White;
        next.FlatStyle=FlatStyle.Flat;
        next.Click += Install;
        cancel.SetBounds(410,300,110,36);
        cancel.Text="Mégse";
        cancel.Click += delegate { Close(); };
        Controls.AddRange(new Control[]{path,browse,progress,status,cancel,next});
        FormClosing += (s,e)=>e.Cancel=busy;
        AcceptButton=next;
        CancelButton=cancel;
    }

    async void Install(object sender,EventArgs args)
    {
        if (done) { Close(); return; }
        busy=true;
        path.Enabled=browse.Enabled=cancel.Enabled=next.Enabled=false;
        try
        {
            destination=Path.GetFullPath(path.Text.Trim());
            status.Text="Fájlok kibontása…";
            var report = new Progress<int>(value=>progress.Value=value);
            await Task.Run(()=>Extract(destination,report));
            done=true;
            progress.Value=100;
            status.Text="Kész! A programot a Launcher.exe fájllal indíthatod.";
            next.Text="Befejezés";
            cancel.Visible=false;
        }
        catch(Exception ex)
        {
            path.Enabled=browse.Enabled=cancel.Enabled=true;
            status.Text=ex.Message;
        }
        finally { busy=false; next.Enabled=true; }
    }
}
