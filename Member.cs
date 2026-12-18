using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;

internal sealed class Member : Form
{
    private const string DnsLabel = @"[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?";
    private static readonly Regex Share = new Regex(
        @"\Ahttps://" + DnsLabel + @"\." + DnsLabel + @"\.ts\.net:(?:8443|9443)/?\z",
        RegexOptions.CultureInvariant);

    private readonly TextBox address = new TextBox();
    private readonly Label message = new Label();
    private readonly Color muted = Color.FromArgb(96, 87, 110);

    // Validate the entire original input before any browser URL normalization.
    private static bool Valid(string value)
    {
        if (String.IsNullOrEmpty(value) || value.Length > 148) return false;
        foreach (char c in value)
            if (c < '!' || c > '~') return false;
        return Share.IsMatch(value.ToLowerInvariant());
    }

    private Member()
    {
        Text = "VEYRIX Member";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(500, 360);
        Font = new Font("Segoe UI", 10);
        BackColor = Color.FromArgb(250, 248, 252);
        ForeColor = Color.FromArgb(45, 33, 61);

        Caption("V E Y R I X", 23, 23, new Font("Georgia", 11), ForeColor);
        Caption("Member access", 53, 43, new Font("Georgia", 24), ForeColor);
        Caption("Paste the sharing link you received from the owner.", 104, 26, Font, muted);
        Caption("Sharing link", 144, 23, new Font(Font, FontStyle.Bold), ForeColor);
        // Keep line breaks from a paste so the validator can reject the whole input.
        address.Multiline = true;
        address.WordWrap = false;
        address.AcceptsReturn = false;
        address.SetBounds(30, 170, 440, 27);
        address.AccessibleName = "Sharing link";
        address.TabIndex = 0;
        address.MaxLength = 256;
        address.TextChanged += delegate { ShowHint(); };
        Controls.Add(address);

        message.SetBounds(27, 202, 446, 42);
        Controls.Add(message);
        ShowHint();

        Button open = new Button();
        open.Text = "Open VEYRIX in browser";
        open.SetBounds(30, 251, 440, 42);
        open.TabIndex = 1;
        open.BackColor = Color.FromArgb(96, 67, 138);
        open.ForeColor = Color.White;
        open.FlatStyle = FlatStyle.Flat;
        open.FlatAppearance.BorderSize = 0;
        open.Click += OpenLink;
        Controls.Add(open);
        AcceptButton = open;
        Caption("Check the owner's address in your browser before signing in. " +
                "Your browser manages the session.", 305, 48, new Font("Segoe UI", 9), muted);
    }

    private void Caption(string text, int top, int height, Font font, Color color)
    {
        Label label = new Label();
        label.SetBounds(27, top, 446, height);
        label.Text = text;
        label.Font = font;
        label.ForeColor = color;
        Controls.Add(label);
    }

    private void ShowHint()
    {
        message.ForeColor = muted;
        message.Text = "Port 8443 works over the internet. For port 9443, connect to the owner's Tailscale network first.";
    }

    private void OpenLink(object sender, EventArgs args)
    {
        string link = address.Text;
        address.Clear();
        address.ClearUndo();
        message.ForeColor = Color.FromArgb(149, 35, 75);
        if (!Valid(link))
        {
            message.Text = "Paste only the owner's HTTPS link ending in .ts.net:8443 or .ts.net:9443.";
            address.Focus();
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo(link) { UseShellExecute = true, Verb = "open" });
            Close();
        }
        catch (Win32Exception) { BrowserError(); }
        catch (InvalidOperationException) { BrowserError(); }
    }

    private void BrowserError()
    {
        message.Text = "Windows could not open the link. Check your default browser and paste the link again.";
        address.Focus();
    }

    private static bool SelfTest()
    {
        string longest = new string('a', 63);
        string valid = "https://host.network.ts.net:8443";
        foreach (string value in new string[] {
            valid, valid + "/", "https://a.b.ts.net:9443", "https://Node-1.Tail2.ts.net:9443/",
            "https://" + longest + "." + longest + ".ts.net:9443/"
        })
            if (!Valid(value)) return false;

        foreach (string value in new string[] {
            null, "", "http://host.network.ts.net:8443", "file:///local", "javascript:alert(1)",
            "https://host.network.ts.net", "https://host.network.ts.net:443",
            "https://host.network.ts.net:08443", "https://host.ts.net:9443",
            "https://extra.host.network.ts.net:9443", "https://bad@host.network.ts.net:8443",
            "https://-host.network.ts.net:8443", "https://host.network-.ts.net:9443",
            "https://a_b.network.ts.net:9443", "https://host..ts.net:8443",
            "https://" + longest + "x.n.ts.net:8443", "https://h\u00f6st.network.ts.net:9443",
            "https://host%2enetwork.ts.net:8443", "https://host.network.ts.net.evil.test:8443",
            valid + "//", valid + "/login", valid + "/..", valid + "?x", valid + "#x",
            valid + "@evil.test", valid + "\\evil", valid + "\n", valid + "\0", " " + valid
        })
            if (Valid(value)) return false;

        using (Member form = new Member())
            return form.Handle != IntPtr.Zero && form.AcceptButton != null && form.address.TextLength == 0;
    }

    [STAThread]
    private static int Main(string[] args)
    {
        bool test = args.Length == 1 && args[0] == "--self-test";
        if (args.Length != 0 && !test) return 2;
        try
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (test) return SelfTest() ? 0 : 1;
            using (Member form = new Member()) Application.Run(form);
            return 0;
        }
        catch (Exception)
        {
            if (!test) MessageBox.Show("Could not start member access.", "VEYRIX Member");
            return 1;
        }
    }
}
