using Certif.Core;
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
        Nav.Children.Add(picker);
        bool reverting = false;
        picker.SelectionChanged += (_, _) =>
        {
            if (reverting || picker.SelectedItem is not Kind target) return;
            Navigate(() => Editor(target.Key, null));
            if (picker.Parent == Nav)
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
        if (code == null) return;
        var panel = new StackPanel { Width = 390 };
        panel.Children.Add(Txt("Votre code de secours", 20, null, true));
        panel.Children.Add(Txt("Conservez ce code dans un endroit privé. Il permet de choisir un nouveau mot de passe depuis l’écran de connexion.", 14));
        var field = new TextBox { Text=code, IsReadOnly=true, Margin=new Thickness(0,15,0,15) };
        panel.Children.Add(field);
        var dialog = SessionDialog("Code de secours", panel);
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
        panel.Children.Add(Txt("Réinitialiser le mot de passe", 20, null, true));
        panel.Children.Add(Txt("Utilisez le code de secours remis lors de votre connexion.", 13));
        var login = AddInput(panel, "Identifiant", initialLogin);
        PasswordBox Secret(string label)
        {
            panel.Children.Add(Txt(label, 12, null, true));
            var box = new PasswordBox { Height=38, Padding=new Thickness(8), Margin=new Thickness(0,4,0,10) };
            panel.Children.Add(box);
            return box;
        }
        var code = Secret("Code de secours");
        var next = Secret("Nouveau mot de passe (4 caractères minimum)");
        var confirmation = Secret("Confirmer le mot de passe");
        var error = Txt("", 12, "#B42318");
        panel.Children.Add(error);
        var dialog = SessionDialog("Mot de passe oublié", panel);
        panel.Children.Add(Btn("Réinitialiser", (_,_) =>
        {
            if (next.Password != confirmation.Password) { error.Text="Les mots de passe ne correspondent pas."; return; }
            try
            {
                store.RecoverPassword(login.Text, code.Password, next.Password);
                dialog.DialogResult = true;
            }
            catch (Exception ex) { error.Text=ex.Message; }
        }, true));
        if (dialog.ShowDialog() == true)
        {
            ShowLogin(false);
            Status.Text = "Mot de passe réinitialisé. Connectez-vous avec le nouveau mot de passe.";
        }
    }
}
