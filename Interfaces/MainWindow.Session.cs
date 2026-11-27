using Certif.Core;
using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Certif.Desktop;

public partial class MainWindow
{
    void ClearSessionView()
    {
        draftTimer?.Stop();
        dirty = false;
        inputs.Clear();
        children.Clear();
        currentRows.Clear();
        versions.Clear();
        selectedId = selectedDocumentId = editingId = null;
        query = filterKind = "";
        showArchived = false;
        listPage = auditPage = 0;
        childHost = null;
        formError = null;
        page = "";
    }

    void AddCertificateMenu()
    {
        var active = Catalog.Kinds.FirstOrDefault(item => item.Label == page);
        var picker = new ComboBox
        {
            ItemsSource = Catalog.Kinds, DisplayMemberPath = nameof(Kind.Label),
            SelectedItem = active, ToolTip = "Ouvrir un formulaire de certificat",
            Margin = new Thickness(10, 2, 8, 8), MinHeight = 34
        };
        Nav.Children.Add(Txt("Certificats", 12, "#D4E0E8", true));
        var choice = new Grid();
        choice.Children.Add(picker);
        if (active == null)
        {
            var hint = Txt("Choisir un formulaire", 12, "#526A7B");
            hint.IsHitTestVisible = false;
            hint.Margin = new Thickness(19, 0, 32, 6);
            hint.VerticalAlignment = VerticalAlignment.Center;
            choice.Children.Add(hint);
        }
        Nav.Children.Add(choice);
        bool reverting = false;
        picker.SelectionChanged += (_, _) =>
        {
            if (reverting || picker.SelectedItem is not Kind target) return;
            Navigate(() => Editor(target.Key, null));
            if (choice.Parent == Nav)
            {
                reverting = true;
                picker.SelectedItem = active;
                reverting = false;
            }
        };
    }

    void RenewRecovery_Click(object sender, RoutedEventArgs e)
    {
        if (user == null || busy) return;
        if (MessageBox.Show("Remplacer votre code de secours actuel ?", "Code de secours", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        try { OfferRecoveryCode(true); }
        catch (UnauthorizedAccessException) { ShowLogin(false); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Code de secours"); }
    }

    void OfferRecoveryCode(bool replace = false)
    {
        var code = store.EnrollRecoveryCode(replace);
        if (code != null) ShowIssuedCode(code);
    }

    void ShowIssuedCode(string code)
    {
        var panel = new StackPanel { Width = 390 };
        panel.Children.Add(Txt("Votre code de secours", 20, null, true));
        panel.Children.Add(Txt("Conservez ce code dans un endroit privé. Il permet de choisir un nouveau mot de passe depuis l’écran de connexion.", 14));
        var field = new TextBox { Text=code, IsReadOnly=true, Margin=new Thickness(0,15,0,15) };
        panel.Children.Add(field);
        var dialog = SessionDialog("Code de secours", panel);
        panel.Children.Add(Btn("Enregistrer une copie personnelle…", (_,_) =>
        {
            var save = new SaveFileDialog { FileName="Code de secours CERTIF.txt", Filter="Fichier texte (*.txt)|*.txt" };
            if (save.ShowDialog(dialog) != true) return;
            try { File.WriteAllText(save.FileName, code); }
            catch (Exception ex) { MessageBox.Show(dialog, ex.Message, "Enregistrement"); }
        }));
        panel.Children.Add(Btn("J’ai noté mon code", (_,_) => dialog.DialogResult=true, true));
        dialog.ShowDialog();
    }

    Window SessionDialog(string title, Panel panel) => new()
    {
        Title = title, Owner = this, Content = Card(panel),
        WindowStartupLocation = WindowStartupLocation.CenterOwner,
        SizeToContent = SizeToContent.WidthAndHeight, ResizeMode = ResizeMode.NoResize
    };

    void ShowRecovery(string initialLogin)
    {
        var panel = new StackPanel { Width = 380 };
        var dialog = SessionDialog("Mot de passe oublié", panel);
        panel.Children.Add(Txt("Quel est votre identifiant ?", 20, null, true));
        var login = AddInput(panel, "Identifiant", initialLogin);
        var notice = Txt("", 12, "#B42318");
        panel.Children.Add(notice);
        panel.Children.Add(Btn("Continuer", (_,_) =>
        {
            if (string.IsNullOrWhiteSpace(login.Text)) { notice.Text="Saisissez votre identifiant."; return; }
            IdentityStep(login.Text.Trim());
        }, true));
        PasswordBox Secret(string label)
        {
            panel.Children.Add(Txt(label, 12, null, true));
            var box = new PasswordBox { Height=38, Padding=new Thickness(8), Margin=new Thickness(0,4,0,10) };
            panel.Children.Add(box);
            return box;
        }
        string? issuedCode = null;
        void IdentityStep(string account)
        {
            panel.Children.Clear();
            panel.Children.Add(Txt("Vérifier votre identité", 20, null, true));
            panel.Children.Add(Txt("Compte : " + account, 14));
            var code = Secret("Votre code de secours");
            var error = Txt("", 12, "#B42318");
            panel.Children.Add(error);
            panel.Children.Add(Btn("Vérifier", (_,_) =>
            {
                try
                {
                    store.VerifyRecoveryCode(account, code.Password);
                    PasswordStep(account, code.Password);
                }
                catch (Exception ex) { error.Text=ex.Message; }
            }, true));
            panel.Children.Add(Btn("Ouvrir ma copie du code…", (_,_) =>
            {
                var open = new OpenFileDialog { Filter="Fichier texte (*.txt)|*.txt" };
                if (open.ShowDialog(dialog) != true) return;
                try
                {
                    if (new FileInfo(open.FileName).Length > 256) throw new InvalidDataException("Sélectionnez le fichier texte remis par CERTIF.");
                    code.Password = File.ReadAllText(open.FileName).Trim();
                }
                catch (Exception ex) { error.Text=ex.Message; }
            }));
            panel.Children.Add(Btn("Je n’ai plus mon code", (_,_) => LostCode(account)));
            code.Focus();
        }

        void PasswordStep(string account, string proof)
        {
            panel.Children.Clear();
            panel.Children.Add(Txt("Choisir un nouveau mot de passe", 20, null, true));
            var next = Secret($"Nouveau mot de passe ({Passwords.MinimumLength} caractères minimum)");
            var confirmation = Secret("Confirmer le mot de passe");
            var error = Txt("", 12, "#B42318");
            panel.Children.Add(error);
            panel.Children.Add(Btn("Enregistrer", (_,_) =>
            {
                if (next.Password != confirmation.Password) { error.Text="Les mots de passe ne correspondent pas."; return; }
                try
                {
                    issuedCode = store.RecoverPassword(account, proof, next.Password);
                    dialog.DialogResult = true;
                }
                catch (Exception ex) { error.Text=ex.Message; }
            }, true));
            next.Focus();
        }
        void LostCode(string account)
        {
            panel.Children.Clear();
            panel.Children.Add(Txt("Récupérer l’accès au compte " + account, 18, null, true));
            panel.Children.Add(Txt("Retrouvez le fichier texte enregistré lors de la remise du code. Revenez ensuite choisir « Ouvrir ma copie du code ». Si vous avez encore une session ouverte, utilisez « Renouveler mon code de secours ».", 14));
            panel.Children.Add(Txt("Pour un compte secrétaire, présentez-vous à l’administrateur avec votre identifiant afin qu’il vérifie votre identité et rétablisse votre accès.", 14));
            panel.Children.Add(Btn("Retour", (_,_) => IdentityStep(account)));
        }

        if (dialog.ShowDialog() == true)
        {
            ShowLogin(false);
            if (issuedCode != null) ShowIssuedCode(issuedCode);
            Status.Text = "Mot de passe réinitialisé. Connectez-vous avec le nouveau mot de passe.";
        }
    }
}
