using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace RenommerDepot
{
    public class MainForm : Form
    {
        private ListBox repoList;
        private TextBox nameBox;
        private Button renameButton;
        private Button refreshButton;
        private Label statusLabel;

        private class Repo
        {
            public string FullName;
            public bool IsPrivate;

            public override string ToString()
            {
                return (IsPrivate ? "privé " : "public") + "   " + FullName;
            }
        }

        public MainForm()
        {
            Text = "Renommer un dépôt GitHub";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(620, 440);
            Font = new Font("Segoe UI", 9f);

            Label topLabel = new Label();
            topLabel.Text = "Choisis un dépôt avec les flèches ↑/↓ :";
            topLabel.AutoSize = true;
            topLabel.Location = new Point(12, 10);
            Controls.Add(topLabel);

            repoList = new ListBox();
            repoList.Location = new Point(12, 34);
            repoList.Size = new Size(596, 260);
            repoList.IntegralHeight = false;
            repoList.DoubleClick += delegate { StartRename(); };
            repoList.SelectedIndexChanged += delegate
            {
                Repo r = repoList.SelectedItem as Repo;
                if (r != null)
                {
                    int slash = r.FullName.IndexOf('/');
                    if (slash >= 0) nameBox.Text = r.FullName.Substring(slash + 1);
                }
            };
            Controls.Add(repoList);

            Label nameLabel = new Label();
            nameLabel.Text = "Nouveau nom :";
            nameLabel.AutoSize = true;
            nameLabel.Location = new Point(12, 306);
            Controls.Add(nameLabel);

            nameBox = new TextBox();
            nameBox.Location = new Point(12, 326);
            nameBox.Size = new Size(430, 23);
            Controls.Add(nameBox);

            renameButton = new Button();
            renameButton.Text = "Renommer";
            renameButton.Location = new Point(452, 324);
            renameButton.Size = new Size(156, 27);
            renameButton.Click += delegate { StartRename(); };
            Controls.Add(renameButton);

            refreshButton = new Button();
            refreshButton.Text = "Actualiser la liste";
            refreshButton.Location = new Point(452, 360);
            refreshButton.Size = new Size(156, 27);
            refreshButton.Click += delegate { LoadRepos(null); };
            Controls.Add(refreshButton);

            statusLabel = new Label();
            statusLabel.Text = "Chargement...";
            statusLabel.Location = new Point(12, 368);
            statusLabel.Size = new Size(430, 50);
            statusLabel.ForeColor = Color.DimGray;
            Controls.Add(statusLabel);

            System.Drawing.Icon appIcon = null;
            try
            {
                using (Stream iconStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("GitHubIcon.ico"))
                {
                    if (iconStream != null) appIcon = new System.Drawing.Icon(iconStream);
                }
            }
            catch { }

            if (appIcon == null)
            {
                try { appIcon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
                catch { }
            }

            if (appIcon != null) Icon = appIcon;

            Shown += delegate { LoadRepos(null); };
        }

        private void SetStatus(string text)
        {
            statusLabel.Text = text;
            statusLabel.Refresh();
        }

        private static string Quote(string value)
        {
            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }

        private static int Run(string file, string args, out string stdout, out string stderr)
        {
            ProcessStartInfo psi = new ProcessStartInfo(file, args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.StandardOutputEncoding = Encoding.UTF8;
            psi.StandardErrorEncoding = Encoding.UTF8;
            psi.EnvironmentVariables["GH_PAGER"] = "";
            psi.EnvironmentVariables["GH_PROMPT_DISABLED"] = "1";

            using (Process p = Process.Start(psi))
            {
                stdout = p.StandardOutput.ReadToEnd();
                stderr = p.StandardError.ReadToEnd();
                p.WaitForExit();
                return p.ExitCode;
            }
        }

        private void LoadRepos(string selectName)
        {
            repoList.Items.Clear();
            nameBox.Clear();
            SetStatus("Chargement des dépôts...");

            string output;
            string error;
            int code;
            try
            {
                string jq = ".[] | [.isPrivate, .nameWithOwner] | @tsv";
                code = Run("gh", "repo list --limit 300 --json nameWithOwner,isPrivate --jq " + Quote(jq), out output, out error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Impossible de lancer gh.\n\n" + ex.Message,
                    "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
                SetStatus("gh introuvable.");
                return;
            }

            if (code != 0)
            {
                string msg = error.Trim().Length > 0 ? error.Trim() : output.Trim();
                MessageBox.Show(this, "Impossible de récupérer la liste des dépôts.\n\n" + msg,
                    "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
                SetStatus("Erreur de chargement.");
                return;
            }

            Repo toSelect = null;
            string[] lines = output.Split(new char[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string rawLine in lines)
            {
                string line = rawLine.TrimEnd('\r');
                if (line.Length == 0) continue;

                string[] parts = line.Split('\t');
                if (parts.Length < 2) continue;

                Repo r = new Repo();
                r.IsPrivate = string.Equals(parts[0], "true", StringComparison.OrdinalIgnoreCase);
                r.FullName = parts[1].Trim();
                repoList.Items.Add(r);

                if (selectName != null &&
                    r.FullName.EndsWith("/" + selectName, StringComparison.OrdinalIgnoreCase))
                {
                    toSelect = r;
                }
            }

            if (repoList.Items.Count == 0)
            {
                SetStatus("Aucun dépôt trouvé.");
                return;
            }

            if (toSelect != null) repoList.SelectedItem = toSelect;
            else repoList.SelectedIndex = 0;

            SetStatus(repoList.Items.Count + " dépôt(s) chargé(s).");
        }

        private void StartRename()
        {
            Repo repo = repoList.SelectedItem as Repo;
            if (repo == null)
            {
                MessageBox.Show(this, "Choisis d'abord un dépôt dans la liste.",
                    "Aucun dépôt", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string newName = Regex.Replace(nameBox.Text.Trim(), @"\s+", "-");
            if (newName.Length == 0)
            {
                MessageBox.Show(this, "Tape un nouveau nom.",
                    "Nom manquant", MessageBoxButtons.OK, MessageBoxIcon.Information);
                nameBox.Focus();
                return;
            }
            if (!Regex.IsMatch(newName, @"^[A-Za-z0-9._-]+$"))
            {
                MessageBox.Show(this, "Nom invalide : " + newName +
                    "\n\nUtilise uniquement des lettres, chiffres, point, tiret ou underscore.",
                    "Nom invalide", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                nameBox.Focus();
                return;
            }

            int slash = repo.FullName.IndexOf('/');
            string owner = repo.FullName.Substring(0, slash);
            string oldName = repo.FullName.Substring(slash + 1);

            if (string.Equals(newName, oldName, StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(this, "Le nouveau nom est identique à l'ancien, rien à faire.",
                    "Aucun changement", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Cursor = Cursors.WaitCursor;
            try
            {
                SetStatus("Renommage de " + repo.FullName + " vers " + newName + "...");

                string output;
                string error;
                int code;
                try
                {
                    code = Run("gh", "repo rename " + newName + " --repo " + repo.FullName + " --yes",
                        out output, out error);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Impossible de lancer gh.\n\n" + ex.Message,
                        "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    SetStatus("gh introuvable.");
                    return;
                }

                if (code != 0)
                {
                    string msg = error.Trim().Length > 0 ? error.Trim() : output.Trim();
                    MessageBox.Show(this, "Échec du renommage.\n\n" + msg +
                        "\n\nLe nom est peut-être déjà pris. Rien n'a changé.",
                        "Échec", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    SetStatus("Échec du renommage.");
                    return;
                }

                string newUrl = "https://github.com/" + owner + "/" + newName;
                SetStatus("Renommé : " + newUrl);

                UpdateLocalClones(repo.FullName, newName, newUrl);

                LoadRepos(newName);
                SetStatus("Renommé : " + newUrl);

                MessageBox.Show(this, "Dépôt renommé !\n\n" + newUrl,
                    "Succès", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void UpdateLocalClones(string oldFullName, string newName, string newUrl)
        {
            string[] roots = new string[]
            {
                Environment.CurrentDirectory,
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "source", "repos")
            };

            List<string> found = new List<string>();
            foreach (string root in roots)
            {
                if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) continue;
                FindGitRepos(root, 2, found);
            }

            if (found.Count == 0)
            {
                SetStatus("Renommé. Aucune copie locale à mettre à jour.");
                return;
            }

            foreach (string dir in found)
            {
                string url;
                string err;
                int code;
                try
                {
                    code = Run("git", "-C " + Quote(dir) + " remote get-url origin", out url, out err);
                }
                catch
                {
                    continue;
                }

                if (code != 0 || NormalizeRepoUrl(url) != oldFullName) continue;

                try
                {
                    Run("git", "-C " + Quote(dir) + " remote set-url origin " + newUrl, out url, out err);
                }
                catch
                {
                    continue;
                }

                string folderName = Path.GetFileName(dir.TrimEnd('\\', '/'));
                if (string.Equals(folderName, newName, StringComparison.OrdinalIgnoreCase)) continue;

                string dest = Path.Combine(Path.GetDirectoryName(dir), newName);
                if (Directory.Exists(dest)) continue;

                DialogResult dr = MessageBox.Show(this,
                    "Copie locale trouvée :\n" + dir +
                    "\n\nRenommer aussi ce dossier en \"" + newName + "\" ?",
                    "Dossier local", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                if (dr == DialogResult.Yes)
                {
                    try
                    {
                        Directory.Move(dir, dest);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, "Impossible de renommer le dossier.\n\n" + ex.Message,
                            "Dossier local", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
            }
        }

        private static void FindGitRepos(string dir, int depth, List<string> result)
        {
            IEnumerable<string> subDirs;
            try
            {
                subDirs = Directory.EnumerateDirectories(dir);
            }
            catch
            {
                return;
            }

            foreach (string sub in subDirs)
            {
                string leaf = Path.GetFileName(sub);
                if (string.Equals(leaf, ".git", StringComparison.OrdinalIgnoreCase))
                {
                    string repoDir = Path.GetDirectoryName(sub);
                    if (!result.Contains(repoDir)) result.Add(repoDir);
                    continue;
                }

                if (depth > 0) FindGitRepos(sub, depth - 1, result);
            }
        }

        private static string NormalizeRepoUrl(string url)
        {
            string u = url.Trim().TrimEnd('/');
            if (u.StartsWith("git@github.com:", StringComparison.OrdinalIgnoreCase))
                u = u.Substring("git@github.com:".Length);
            else if (u.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase))
                u = u.Substring("https://github.com/".Length);
            else if (u.StartsWith("http://github.com/", StringComparison.OrdinalIgnoreCase))
                u = u.Substring("http://github.com/".Length);

            if (u.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
                u = u.Substring(0, u.Length - 4);

            return u;
        }

        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
