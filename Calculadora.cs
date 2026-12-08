using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.ComponentModel;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Calculadora
{
    internal sealed class MainForm : Form
    {
        private readonly Label expressionLabel;
        private readonly Label displayLabel;
        private readonly ListBox historyList;
        private readonly Label memoryLabel;
        private readonly VikingMascot mascot;
        private readonly System.Windows.Media.MediaPlayer musicPlayer;
        private readonly System.Windows.Media.MediaPlayer shoutPlayer;
        private readonly string audioTempDirectory;
        private readonly Panel calculatorPage;
        private readonly Panel cryptoPage;
        private readonly CompoundInterestPage interestPage;
        private readonly InvestmentGoalPage goalPage;
        private readonly LoanCalculatorPage loanPage;
        private readonly CurrencyConverterPage currencyPage;
        private readonly MeasurementConverterPage measurementPage;
        private readonly RetirementPage retirementPage;
        private readonly FinanceToolsPage financeToolsPage;
        private readonly Button calculatorTabButton;
        private readonly Button cryptoTabButton;
        private readonly Button interestTabButton;
        private readonly Button goalTabButton;
        private readonly Button loanTabButton;
        private readonly Button currencyTabButton;
        private readonly Button measureTabButton;
        private readonly Button retirementTabButton;
        private readonly Button financeToolsTabButton;
        private readonly Panel calculatorTabUnderline;
        private readonly Panel cryptoTabUnderline;
        private readonly Panel interestTabUnderline;
        private readonly Panel goalTabUnderline;
        private readonly Panel loanTabUnderline;
        private readonly Panel currencyTabUnderline;
        private readonly Panel measureTabUnderline;
        private readonly Panel retirementTabUnderline;
        private readonly Panel financeToolsTabUnderline;
        private readonly DataGridView cryptoGrid;
        private readonly Label cryptoStatus;
        private readonly TextBox cryptoSearchBox;
        private readonly Button cryptoSearchButton;
        private readonly ComboBox cryptoCoinCombo;
        private readonly Button cryptoMarketsButton;
        private readonly Button cryptoRefreshButton;
        private readonly Button cryptoUsePriceButton;
        private readonly BackgroundWorker cryptoWorker;
        private readonly BackgroundWorker updateCheckWorker;
        private readonly BackgroundWorker updateDownloadWorker;
        private readonly Button updateButton;
        private UpdateCheckResult pendingUpdate;
        private bool manualUpdateCheck;
        private readonly System.Windows.Forms.Timer cryptoRefreshTimer;
        private readonly System.Windows.Forms.Timer pageTransitionTimer;
        private Control selectedPage;
        private Control transitionPage;
        private Panel transitionUnderline;
        private Button transitionTab;
        private int transitionFrame;
        private readonly Dictionary<string, List<CoinPaprikaCoin>> cryptoSearchCache = new Dictionary<string, List<CoinPaprikaCoin>>(StringComparer.OrdinalIgnoreCase);
        private string activeCoinId;
        private string activeCoinName;
        private string activeCoinSymbol;
        private DateTime cryptoRetryNotBefore = DateTime.MinValue;
        private bool shoutReady;
        private bool shoutQueued;
        private bool musicEnabled = true;
        private bool effectsEnabled = true;
        private string current = "0";
        private double accumulator = 0;
        private double memory = 0;
        private string pendingOperator = null;
        private bool startNewNumber = true;
        private bool hasAccumulator = false;

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr handle, int message, IntPtr wParam, IntPtr lParam);

        public MainForm()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            UpdateStyles();
            Text = "RÚN  ·  Calculadora Nórdica";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(950, 790);
            BackColor = Color.FromArgb(100, 76, 51);
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 11F);
            KeyPreview = true;
            KeyDown += HandleKeyDown;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Panel frame = new BufferedPanel();
            frame.SetBounds(1, 1, 948, 788);
            frame.BackColor = Color.FromArgb(13, 22, 30);
            Controls.Add(frame);

            Panel titleBar = new Panel();
            titleBar.SetBounds(0, 0, 948, 38);
            titleBar.BackColor = Color.FromArgb(13, 22, 30);
            titleBar.MouseDown += BeginWindowDrag;
            frame.Controls.Add(titleBar);

            Label titleRune = new Label();
            titleRune.SetBounds(16, 2, 30, 33);
            titleRune.Text = "ᚱ";
            titleRune.ForeColor = Color.FromArgb(239, 204, 139);
            titleRune.Font = new Font("Georgia", 17F, FontStyle.Bold);
            titleRune.TextAlign = ContentAlignment.MiddleCenter;
            titleRune.BackColor = Color.Transparent;
            titleRune.MouseDown += BeginWindowDrag;
            titleBar.Controls.Add(titleRune);

            Label windowTitle = new Label();
            windowTitle.SetBounds(52, 2, 520, 33);
            windowTitle.Text = "RÚN  ·  CALCULADORA NÓRDICA";
            windowTitle.ForeColor = Color.FromArgb(218, 222, 211);
            windowTitle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            windowTitle.TextAlign = ContentAlignment.MiddleLeft;
            windowTitle.BackColor = Color.Transparent;
            windowTitle.MouseDown += BeginWindowDrag;
            titleBar.Controls.Add(windowTitle);

            updateButton = new SmoothButton();
            updateButton.SetBounds(724, 4, 124, 30);
            updateButton.Text = "⟳  ATUALIZAÇÕES";
            updateButton.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            updateButton.ForeColor = Color.FromArgb(239, 204, 139);
            updateButton.BackColor = Color.FromArgb(39, 57, 63);
            updateButton.FlatStyle = FlatStyle.Flat;
            updateButton.FlatAppearance.BorderSize = 0;
            updateButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(48, 71, 76);
            updateButton.Cursor = Cursors.Hand;
            updateButton.Click += delegate
            {
                if (pendingUpdate != null && pendingUpdate.IsUpdateAvailable) PromptToInstallUpdate();
                else CheckForUpdates(true);
            };
            titleBar.Controls.Add(updateButton);

            updateCheckWorker = new BackgroundWorker();
            updateCheckWorker.DoWork += CheckForUpdateInBackground;
            updateCheckWorker.RunWorkerCompleted += UpdateCheckCompleted;
            updateDownloadWorker = new BackgroundWorker();
            updateDownloadWorker.DoWork += DownloadUpdateInBackground;
            updateDownloadWorker.RunWorkerCompleted += UpdateDownloadCompleted;

            Button minimizeButton = new SmoothButton();
            minimizeButton.SetBounds(856, 0, 44, 38);
            minimizeButton.Text = "—";
            minimizeButton.Font = new Font("Segoe UI", 11F);
            minimizeButton.ForeColor = Color.FromArgb(191, 203, 199);
            minimizeButton.BackColor = Color.FromArgb(13, 22, 30);
            minimizeButton.FlatStyle = FlatStyle.Flat;
            minimizeButton.FlatAppearance.BorderSize = 0;
            minimizeButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 57, 63);
            minimizeButton.TabStop = false;
            minimizeButton.Click += delegate { WindowState = FormWindowState.Minimized; };
            titleBar.Controls.Add(minimizeButton);

            Button closeButton = new SmoothButton();
            closeButton.SetBounds(900, 0, 48, 38);
            closeButton.Text = "×";
            closeButton.Font = new Font("Segoe UI", 16F);
            closeButton.ForeColor = Color.FromArgb(191, 203, 199);
            closeButton.BackColor = Color.FromArgb(13, 22, 30);
            closeButton.FlatStyle = FlatStyle.Flat;
            closeButton.FlatAppearance.BorderSize = 0;
            closeButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(154, 58, 51);
            closeButton.TabStop = false;
            closeButton.Click += delegate { Close(); };
            titleBar.Controls.Add(closeButton);

            Panel tabsStrip = new BufferedPanel();
            tabsStrip.SetBounds(0, 38, 948, 39);
            tabsStrip.BackColor = Color.FromArgb(13, 22, 30);
            frame.Controls.Add(tabsStrip);

            calculatorTabButton = new SmoothButton();
            calculatorTabButton.SetBounds(14, 0, 102, 36);
            calculatorTabButton.Text = "CALC";
            calculatorTabButton.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            calculatorTabButton.Text = "ᚱ  CALCULADORA";
            calculatorTabButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            calculatorTabButton.Text = "CALCULADORA";
            calculatorTabButton.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            calculatorTabButton.FlatStyle = FlatStyle.Flat;
            calculatorTabButton.UseVisualStyleBackColor = false;
            calculatorTabButton.FlatAppearance.BorderSize = 0;
            calculatorTabButton.TabStop = false;
            calculatorTabButton.Cursor = Cursors.Hand;
            calculatorTabButton.Click += delegate { SelectCalculatorPage(); };
            tabsStrip.Controls.Add(calculatorTabButton);

            cryptoTabButton = new SmoothButton();
            cryptoTabButton.SetBounds(116, 0, 102, 36);
            cryptoTabButton.Text = "CRIPTOS";
            cryptoTabButton.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            cryptoTabButton.Text = "₿  CRIPTOMOEDAS";
            cryptoTabButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            cryptoTabButton.Text = "CRIPTOS";
            cryptoTabButton.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            cryptoTabButton.FlatStyle = FlatStyle.Flat;
            cryptoTabButton.UseVisualStyleBackColor = false;
            cryptoTabButton.FlatAppearance.BorderSize = 0;
            cryptoTabButton.TabStop = false;
            cryptoTabButton.Cursor = Cursors.Hand;
            cryptoTabButton.Click += delegate { SelectCryptoPage(); };
            tabsStrip.Controls.Add(cryptoTabButton);

            interestTabButton = new SmoothButton();
            interestTabButton.SetBounds(218, 0, 102, 36);
            interestTabButton.Text = "JUROS";
            interestTabButton.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            interestTabButton.Text = "ᚷ  JUROS COMPOSTOS";
            interestTabButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            interestTabButton.Text = "JUROS";
            interestTabButton.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            interestTabButton.FlatStyle = FlatStyle.Flat;
            interestTabButton.UseVisualStyleBackColor = false;
            interestTabButton.FlatAppearance.BorderSize = 0;
            interestTabButton.TabStop = false;
            interestTabButton.Cursor = Cursors.Hand;
            interestTabButton.Click += delegate { SelectInterestPage(); };
            tabsStrip.Controls.Add(interestTabButton);

            goalTabButton = new SmoothButton();
            goalTabButton.SetBounds(320, 0, 102, 36);
            goalTabButton.Text = "META";
            goalTabButton.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            goalTabButton.Text = "ᚷ  META DE INVESTIMENTO";
            goalTabButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            goalTabButton.Text = "META";
            goalTabButton.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            goalTabButton.FlatStyle = FlatStyle.Flat;
            goalTabButton.UseVisualStyleBackColor = false;
            goalTabButton.FlatAppearance.BorderSize = 0;
            goalTabButton.TabStop = false;
            goalTabButton.Cursor = Cursors.Hand;
            goalTabButton.Click += delegate { SelectGoalPage(); };
            tabsStrip.Controls.Add(goalTabButton);

            loanTabButton = new SmoothButton();
            loanTabButton.SetBounds(422, 0, 102, 36);
            loanTabButton.Text = "EMPRÉST.";
            loanTabButton.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            loanTabButton.Text = "ᚷ  EMPRÉSTIMOS";
            loanTabButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            loanTabButton.Text = "EMPRESTIMOS";
            loanTabButton.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            loanTabButton.FlatStyle = FlatStyle.Flat;
            loanTabButton.UseVisualStyleBackColor = false;
            loanTabButton.FlatAppearance.BorderSize = 0;
            loanTabButton.TabStop = false;
            loanTabButton.Cursor = Cursors.Hand;
            loanTabButton.Click += delegate { SelectLoanPage(); };
            tabsStrip.Controls.Add(loanTabButton);

            currencyTabButton = new SmoothButton();
            currencyTabButton.SetBounds(524, 0, 102, 36);
            currencyTabButton.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            currencyTabButton.Text = "ᚷ  MOEDAS";
            currencyTabButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            currencyTabButton.Text = "MOEDAS";
            currencyTabButton.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            currencyTabButton.FlatStyle = FlatStyle.Flat;
            currencyTabButton.UseVisualStyleBackColor = false;
            currencyTabButton.FlatAppearance.BorderSize = 0;
            currencyTabButton.TabStop = false;
            currencyTabButton.Cursor = Cursors.Hand;
            currencyTabButton.Click += delegate { SelectCurrencyPage(); };
            tabsStrip.Controls.Add(currencyTabButton);

            measureTabButton = new SmoothButton();
            measureTabButton.SetBounds(626, 0, 102, 36);
            measureTabButton.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            measureTabButton.Text = "ᚷ  MEDIDAS";
            measureTabButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            measureTabButton.Text = "MEDIDAS";
            measureTabButton.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            measureTabButton.FlatStyle = FlatStyle.Flat;
            measureTabButton.UseVisualStyleBackColor = false;
            measureTabButton.FlatAppearance.BorderSize = 0;
            measureTabButton.TabStop = false;
            measureTabButton.Cursor = Cursors.Hand;
            measureTabButton.Click += delegate { SelectMeasurePage(); };
            tabsStrip.Controls.Add(measureTabButton);

            retirementTabButton = new SmoothButton();
            retirementTabButton.SetBounds(728, 0, 102, 36);
            retirementTabButton.Text = "APOSENT.";
            retirementTabButton.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            retirementTabButton.FlatStyle = FlatStyle.Flat;
            retirementTabButton.UseVisualStyleBackColor = false;
            retirementTabButton.FlatAppearance.BorderSize = 0;
            retirementTabButton.TabStop = false;
            retirementTabButton.Cursor = Cursors.Hand;
            retirementTabButton.Click += delegate { SelectRetirementPage(); };
            tabsStrip.Controls.Add(retirementTabButton);

            financeToolsTabButton = new SmoothButton();
            financeToolsTabButton.SetBounds(830, 0, 102, 36);
            financeToolsTabButton.Text = "FINANÇAS";
            financeToolsTabButton.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            financeToolsTabButton.FlatStyle = FlatStyle.Flat;
            financeToolsTabButton.UseVisualStyleBackColor = false;
            financeToolsTabButton.FlatAppearance.BorderSize = 0;
            financeToolsTabButton.TabStop = false;
            financeToolsTabButton.Cursor = Cursors.Hand;
            financeToolsTabButton.Click += delegate { SelectFinanceToolsPage(); };
            tabsStrip.Controls.Add(financeToolsTabButton);

            calculatorTabUnderline = new Panel();
            calculatorTabUnderline.SetBounds(14, 35, 102, 3);
            tabsStrip.Controls.Add(calculatorTabUnderline);
            cryptoTabUnderline = new Panel();
            cryptoTabUnderline.SetBounds(116, 35, 102, 3);
            tabsStrip.Controls.Add(cryptoTabUnderline);
            interestTabUnderline = new Panel();
            interestTabUnderline.SetBounds(218, 35, 102, 3);
            tabsStrip.Controls.Add(interestTabUnderline);
            goalTabUnderline = new Panel();
            goalTabUnderline.SetBounds(320, 35, 102, 3);
            tabsStrip.Controls.Add(goalTabUnderline);

            loanTabUnderline = new Panel();
            loanTabUnderline.SetBounds(422, 35, 102, 3);
            tabsStrip.Controls.Add(loanTabUnderline);
            currencyTabUnderline = new Panel();
            currencyTabUnderline.SetBounds(524, 35, 102, 3);
            tabsStrip.Controls.Add(currencyTabUnderline);
            measureTabUnderline = new Panel();
            measureTabUnderline.SetBounds(626, 35, 102, 3);
            tabsStrip.Controls.Add(measureTabUnderline);
            retirementTabUnderline = new Panel();
            retirementTabUnderline.SetBounds(728, 35, 102, 3);
            tabsStrip.Controls.Add(retirementTabUnderline);
            financeToolsTabUnderline = new Panel();
            financeToolsTabUnderline.SetBounds(830, 35, 102, 3);
            tabsStrip.Controls.Add(financeToolsTabUnderline);

            Panel pageHost = new BufferedPanel();
            pageHost.SetBounds(0, 77, 948, 710);
            pageHost.BackColor = Color.FromArgb(13, 22, 30);
            frame.Controls.Add(pageHost);

            calculatorPage = new BufferedPanel();
            calculatorPage.SetBounds(14, 0, 920, 710);
            calculatorPage.BackColor = Color.FromArgb(13, 22, 30);
            pageHost.Controls.Add(calculatorPage);

            cryptoPage = new BufferedPanel();
            cryptoPage.SetBounds(14, 0, 920, 710);
            cryptoPage.BackColor = Color.FromArgb(13, 22, 30);
            cryptoPage.Visible = false;
            pageHost.Controls.Add(cryptoPage);

            interestPage = new CompoundInterestPage();
            interestPage.SetBounds(14, 0, 920, 710);
            interestPage.Visible = false;
            pageHost.Controls.Add(interestPage);

            goalPage = new InvestmentGoalPage();
            goalPage.SetBounds(14, 0, 920, 710);
            goalPage.Visible = false;
            pageHost.Controls.Add(goalPage);

            loanPage = new LoanCalculatorPage();
            loanPage.SetBounds(14, 0, 920, 710);
            loanPage.Visible = false;
            pageHost.Controls.Add(loanPage);

            currencyPage = new CurrencyConverterPage();
            currencyPage.SetBounds(14, 0, 920, 710);
            currencyPage.Visible = false;
            pageHost.Controls.Add(currencyPage);

            measurementPage = new MeasurementConverterPage();
            measurementPage.SetBounds(14, 0, 920, 710);
            measurementPage.Visible = false;
            pageHost.Controls.Add(measurementPage);

            retirementPage = new RetirementPage();
            retirementPage.SetBounds(14, 0, 920, 710);
            retirementPage.Visible = false;
            pageHost.Controls.Add(retirementPage);

            financeToolsPage = new FinanceToolsPage();
            financeToolsPage.SetBounds(14, 0, 920, 710);
            financeToolsPage.Visible = false;
            pageHost.Controls.Add(financeToolsPage);

            selectedPage = calculatorPage;
            pageTransitionTimer = new System.Windows.Forms.Timer();
            pageTransitionTimer.Interval = 15;
            pageTransitionTimer.Tick += AnimatePageTransition;
            FormClosed += delegate { pageTransitionTimer.Stop(); pageTransitionTimer.Dispose(); };

            Label cryptoTitle = new Label();
            cryptoTitle.SetBounds(28, 24, 590, 38);
            cryptoTitle.Text = "COTAÇÕES DO MERCADO";
            cryptoTitle.ForeColor = Color.FromArgb(239, 204, 139);
            cryptoTitle.Font = new Font("Georgia", 17F, FontStyle.Bold);
            cryptoPage.Controls.Add(cryptoTitle);

            Label cryptoSubtitle = new Label();
            cryptoSubtitle.SetBounds(30, 63, 690, 24);
            cryptoSubtitle.Text = "Pesquise por nome ou sigla e compare mercados de várias corretoras · preços em reais";
            cryptoSubtitle.ForeColor = Color.FromArgb(160, 178, 179);
            cryptoSubtitle.Font = new Font("Segoe UI", 9F);
            cryptoPage.Controls.Add(cryptoSubtitle);

            cryptoSearchBox = new TextBox();
            cryptoSearchBox.SetBounds(28, 94, 270, 34);
            cryptoSearchBox.Font = new Font("Segoe UI", 10F);
            cryptoSearchBox.BackColor = Color.FromArgb(23, 38, 47);
            cryptoSearchBox.ForeColor = Color.FromArgb(133, 157, 164);
            cryptoSearchBox.BorderStyle = BorderStyle.FixedSingle;
            cryptoSearchBox.Tag = "Nome ou sigla (ex.: BTC)";
            cryptoSearchBox.Text = cryptoSearchBox.Tag as string;
            cryptoSearchBox.Enter += delegate
            {
                if (cryptoSearchBox.Text == (string)cryptoSearchBox.Tag)
                {
                    cryptoSearchBox.Text = "";
                    cryptoSearchBox.ForeColor = Color.FromArgb(235, 231, 216);
                }
            };
            cryptoSearchBox.Leave += delegate
            {
                if (String.IsNullOrWhiteSpace(cryptoSearchBox.Text))
                {
                    cryptoSearchBox.Text = cryptoSearchBox.Tag as string;
                    cryptoSearchBox.ForeColor = Color.FromArgb(133, 157, 164);
                }
            };
            cryptoSearchBox.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    SearchCryptoCoins();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            };
            cryptoPage.Controls.Add(cryptoSearchBox);

            cryptoSearchButton = new SmoothButton();
            cryptoSearchButton.SetBounds(306, 93, 100, 36);
            cryptoSearchButton.Text = "Pesquisar";
            cryptoSearchButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            cryptoSearchButton.BackColor = Color.FromArgb(48, 71, 76);
            cryptoSearchButton.ForeColor = Color.FromArgb(239, 225, 194);
            cryptoSearchButton.FlatStyle = FlatStyle.Flat;
            cryptoSearchButton.FlatAppearance.BorderSize = 0;
            cryptoSearchButton.Cursor = Cursors.Hand;
            cryptoSearchButton.Click += delegate { SearchCryptoCoins(); };
            cryptoPage.Controls.Add(cryptoSearchButton);

            cryptoCoinCombo = new ComboBox();
            cryptoCoinCombo.SetBounds(414, 93, 270, 36);
            cryptoCoinCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            cryptoCoinCombo.FlatStyle = FlatStyle.Flat;
            cryptoCoinCombo.Font = new Font("Segoe UI", 9F);
            cryptoCoinCombo.BackColor = Color.FromArgb(23, 38, 47);
            cryptoCoinCombo.ForeColor = Color.FromArgb(235, 231, 216);
            cryptoCoinCombo.Enabled = false;
            cryptoCoinCombo.SelectedIndexChanged += delegate
            {
                cryptoMarketsButton.Enabled = cryptoCoinCombo.SelectedItem is CoinPaprikaCoin;
            };
            cryptoPage.Controls.Add(cryptoCoinCombo);

            cryptoMarketsButton = new SmoothButton();
            cryptoMarketsButton.SetBounds(692, 93, 196, 36);
            cryptoMarketsButton.Text = "Ver mercados";
            cryptoMarketsButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            cryptoMarketsButton.BackColor = Color.FromArgb(170, 112, 53);
            cryptoMarketsButton.ForeColor = Color.White;
            cryptoMarketsButton.FlatStyle = FlatStyle.Flat;
            cryptoMarketsButton.FlatAppearance.BorderSize = 0;
            cryptoMarketsButton.Enabled = false;
            cryptoMarketsButton.Cursor = Cursors.Hand;
            cryptoMarketsButton.Click += delegate { LoadSelectedCoinMarkets(); };
            cryptoPage.Controls.Add(cryptoMarketsButton);

            cryptoUsePriceButton = new SmoothButton();
            cryptoUsePriceButton.SetBounds(612, 28, 142, 40);
            cryptoUsePriceButton.Text = "Usar cotação";
            cryptoUsePriceButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            cryptoUsePriceButton.BackColor = Color.FromArgb(170, 112, 53);
            cryptoUsePriceButton.ForeColor = Color.White;
            cryptoUsePriceButton.FlatStyle = FlatStyle.Flat;
            cryptoUsePriceButton.FlatAppearance.BorderSize = 0;
            cryptoUsePriceButton.Enabled = false;
            cryptoUsePriceButton.Cursor = Cursors.Hand;
            cryptoUsePriceButton.Click += delegate { UseSelectedCryptoPrice(); };
            cryptoPage.Controls.Add(cryptoUsePriceButton);

            cryptoRefreshButton = new SmoothButton();
            cryptoRefreshButton.SetBounds(766, 28, 122, 40);
            cryptoRefreshButton.Text = "↻  Atualizar";
            cryptoRefreshButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            cryptoRefreshButton.BackColor = Color.FromArgb(48, 71, 76);
            cryptoRefreshButton.ForeColor = Color.FromArgb(239, 225, 194);
            cryptoRefreshButton.FlatStyle = FlatStyle.Flat;
            cryptoRefreshButton.FlatAppearance.BorderSize = 0;
            cryptoRefreshButton.Cursor = Cursors.Hand;
            cryptoPage.Controls.Add(cryptoRefreshButton);

            cryptoStatus = new Label();
            cryptoStatus.SetBounds(30, 620, 850, 22);
            cryptoStatus.Text = "Pesquise uma moeda para comparar os mercados em reais.";
            cryptoStatus.ForeColor = Color.FromArgb(133, 157, 164);
            cryptoStatus.Font = new Font("Segoe UI", 8.5F);
            cryptoPage.Controls.Add(cryptoStatus);

            cryptoGrid = new DataGridView();
            cryptoGrid.SetBounds(28, 137, 860, 477);
            cryptoGrid.ReadOnly = true;
            cryptoGrid.AllowUserToAddRows = false;
            cryptoGrid.AllowUserToDeleteRows = false;
            cryptoGrid.AllowUserToResizeRows = false;
            cryptoGrid.RowHeadersVisible = false;
            cryptoGrid.MultiSelect = false;
            cryptoGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            cryptoGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            cryptoGrid.BackgroundColor = Color.FromArgb(23, 38, 47);
            cryptoGrid.BorderStyle = BorderStyle.None;
            cryptoGrid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            cryptoGrid.GridColor = Color.FromArgb(47, 65, 70);
            cryptoGrid.EnableHeadersVisualStyles = false;
            cryptoGrid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            cryptoGrid.ColumnHeadersHeight = 42;
            cryptoGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(39, 57, 63);
            cryptoGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(239, 204, 139);
            cryptoGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            cryptoGrid.DefaultCellStyle.BackColor = Color.FromArgb(23, 38, 47);
            cryptoGrid.DefaultCellStyle.ForeColor = Color.FromArgb(235, 231, 216);
            cryptoGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(48, 71, 76);
            cryptoGrid.DefaultCellStyle.SelectionForeColor = Color.White;
            cryptoGrid.DefaultCellStyle.Font = new Font("Segoe UI", 10F);
            cryptoGrid.DefaultCellStyle.Padding = new Padding(7, 0, 3, 0);
            cryptoGrid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(26, 43, 52);
            cryptoGrid.RowTemplate.Height = 36;
            cryptoGrid.Columns.Add("rank", "#");
            cryptoGrid.Columns.Add("exchange", "CORRETORA");
            cryptoGrid.Columns.Add("pair", "PAR");
            cryptoGrid.Columns.Add("price", "PREÇO EST. (BRL)");
            cryptoGrid.Columns.Add("volume24h", "VOLUME 24H (BRL)");
            cryptoGrid.Columns.Add("updated", "ATUALIZADO");
            cryptoGrid.Columns[0].FillWeight = 24;
            cryptoGrid.Columns[1].FillWeight = 100;
            cryptoGrid.Columns[2].FillWeight = 78;
            cryptoGrid.Columns[3].FillWeight = 112;
            cryptoGrid.Columns[4].FillWeight = 118;
            cryptoGrid.Columns[5].FillWeight = 72;
            cryptoGrid.SelectionChanged += delegate { UpdateCryptoUseButton(); };
            cryptoGrid.CellDoubleClick += delegate { UseSelectedCryptoPrice(); };
            cryptoPage.Controls.Add(cryptoGrid);

            LinkLabel cryptoAttribution = new LinkLabel();
            cryptoAttribution.SetBounds(30, 650, 850, 24);
            cryptoAttribution.Text = "Powered by CoinPaprika  ·  até 12 mercados spot  ·  valores convertidos para reais";
            cryptoAttribution.ForeColor = Color.FromArgb(133, 157, 164);
            cryptoAttribution.LinkColor = Color.FromArgb(210, 178, 122);
            cryptoAttribution.ActiveLinkColor = Color.FromArgb(239, 204, 139);
            cryptoAttribution.VisitedLinkColor = Color.FromArgb(210, 178, 122);
            cryptoAttribution.LinkArea = new LinkArea(11, 11);
            cryptoAttribution.Font = new Font("Segoe UI", 10F);
            cryptoAttribution.LinkClicked += delegate { try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://coinpaprika.com/api") { UseShellExecute = true }); } catch { } };
            cryptoPage.Controls.Add(cryptoAttribution);

            cryptoWorker = new BackgroundWorker();
            cryptoWorker.DoWork += delegate(object sender, DoWorkEventArgs e)
            {
                CryptoWorkerInput input = e.Argument as CryptoWorkerInput;
                if (input == null) throw new InvalidOperationException("Pedido de cotação inválido.");
                if (input.IsSearch)
                    e.Result = new CryptoCoinSearchResult { Query = input.Query, Coins = DownloadCryptoCoins(input.Query) };
                else
                    e.Result = DownloadCryptoMarkets(input.CoinId, input.CoinName, input.CoinSymbol);
            };
            cryptoWorker.RunWorkerCompleted += CryptoWorkerCompleted;
            cryptoRefreshButton.Click += delegate { RefreshCryptoMarkets(); };

            cryptoRefreshTimer = new System.Windows.Forms.Timer();
            cryptoRefreshTimer.Interval = 180000;
            cryptoRefreshTimer.Tick += delegate { if (cryptoPage.Visible && !String.IsNullOrEmpty(activeCoinId)) RefreshCryptoMarkets(); };
            cryptoRefreshTimer.Start();
            SelectCalculatorPage();

            VikingBackdrop backdrop = new VikingBackdrop();
            backdrop.Dock = DockStyle.Fill;
            calculatorPage.Controls.Add(backdrop);
            backdrop.SendToBack();

            BrandMark brand = new BrandMark();
            brand.SetBounds(24, 22, 56, 64);
            calculatorPage.Controls.Add(brand);

            Label title = new Label();
            title.SetBounds(92, 22, 410, 36);
            title.Text = "RÚN  /  CALCULADORA";
            title.ForeColor = Color.FromArgb(239, 204, 139);
            title.Font = new Font("Georgia", 17F, FontStyle.Bold);
            title.BackColor = Color.Transparent;
            calculatorPage.Controls.Add(title);

            Label subtitle = new Label();
            subtitle.SetBounds(94, 58, 410, 22);
            subtitle.Text = "SABEDORIA ANTIGA. CONTAS PRECISAS.";
            subtitle.ForeColor = Color.FromArgb(133, 157, 164);
            subtitle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            subtitle.BackColor = Color.Transparent;
            calculatorPage.Controls.Add(subtitle);

            RoundButton musicButton = new RoundButton();
            musicButton.SetBounds(614, 32, 82, 36); musicButton.CornerRadius = 12;
            musicButton.Text = "♫  ON"; musicButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            musicButton.BackColor = Color.FromArgb(48, 71, 76); musicButton.ForeColor = Color.FromArgb(239, 204, 139);
            musicButton.Click += delegate { musicEnabled = !musicEnabled; musicButton.Text = musicEnabled ? "♫  ON" : "♫  OFF"; if (musicEnabled && musicPlayer != null) { musicPlayer.Position = TimeSpan.Zero; musicPlayer.Play(); } else if (musicPlayer != null) musicPlayer.Pause(); };
            calculatorPage.Controls.Add(musicButton);

            RoundButton effectsButton = new RoundButton();
            effectsButton.SetBounds(704, 32, 82, 36); effectsButton.CornerRadius = 12;
            effectsButton.Text = "FX  ON"; effectsButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            effectsButton.BackColor = Color.FromArgb(48, 71, 76); effectsButton.ForeColor = Color.FromArgb(239, 204, 139);
            effectsButton.Click += delegate { effectsEnabled = !effectsEnabled; effectsButton.Text = effectsEnabled ? "FX  ON" : "FX  OFF"; if (!effectsEnabled) shoutQueued = false; };
            calculatorPage.Controls.Add(effectsButton);

            Panel displayPanel = new Panel();
            displayPanel.SetBounds(24, 112, 528, 126);
            displayPanel.BackColor = Color.FromArgb(23, 38, 47);
            displayPanel.Region = new Region(RoundedRectangle(new Rectangle(0, 0, 528, 126), 20));
            calculatorPage.Controls.Add(displayPanel);

            expressionLabel = new Label();
            expressionLabel.SetBounds(25, 20, 475, 26);
            expressionLabel.TextAlign = ContentAlignment.MiddleRight;
            expressionLabel.ForeColor = Color.FromArgb(145, 166, 169);
            expressionLabel.Font = new Font("Segoe UI", 10F);
            expressionLabel.BackColor = Color.Transparent;
            displayPanel.Controls.Add(expressionLabel);

            displayLabel = new SmoothValueLabel();
            displayLabel.SetBounds(25, 46, 475, 66);
            displayLabel.TextAlign = ContentAlignment.MiddleRight;
            displayLabel.Font = new Font("Georgia", 36F, FontStyle.Bold);
            displayLabel.AutoEllipsis = true;
            displayLabel.Text = current;
            displayLabel.ForeColor = Color.FromArgb(245, 239, 220);
            displayLabel.BackColor = Color.Transparent;
            displayPanel.Controls.Add(displayLabel);

            ContextMenuStrip displayMenu = new ContextMenuStrip();
            displayMenu.Items.Add("Copiar valor", null, delegate { CopyCurrentValue(); });
            displayMenu.Items.Add("Colar número", null, delegate { PasteNumber(); });
            displayLabel.ContextMenuStrip = displayMenu;

            memoryLabel = new Label();
            memoryLabel.SetBounds(25, 5, 30, 18);
            memoryLabel.Text = "M";
            memoryLabel.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            memoryLabel.ForeColor = Color.FromArgb(221, 174, 99);
            memoryLabel.Visible = false;
            displayPanel.Controls.Add(memoryLabel);

            Panel historyPanel = new Panel();
            historyPanel.SetBounds(580, 112, 316, 574);
            historyPanel.BackColor = Color.FromArgb(23, 38, 47);
            historyPanel.Region = new Region(RoundedRectangle(new Rectangle(0, 0, 316, 574), 20));
            calculatorPage.Controls.Add(historyPanel);

            Label historyTitle = new Label();
            historyTitle.SetBounds(20, 18, 210, 30);
            historyTitle.Text = "ᚱ  CRÔNICA DAS CONTAS";
            historyTitle.ForeColor = Color.FromArgb(239, 204, 139);
            historyTitle.Font = new Font("Georgia", 10F, FontStyle.Bold);
            historyPanel.Controls.Add(historyTitle);

            RoundButton clearHistory = new RoundButton();
            clearHistory.Text = "Limpar";
            clearHistory.SetBounds(238, 16, 62, 30);
            clearHistory.CornerRadius = 10;
            clearHistory.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            clearHistory.BackColor = Color.FromArgb(50, 66, 70);
            clearHistory.ForeColor = Color.FromArgb(239, 225, 194);
            clearHistory.Click += delegate { historyList.Items.Clear(); };
            historyPanel.Controls.Add(clearHistory);

            historyList = new ListBox();
            historyList.SetBounds(18, 58, 280, 300);
            historyList.BorderStyle = BorderStyle.None;
            historyList.BackColor = Color.FromArgb(23, 38, 47);
            historyList.ForeColor = Color.FromArgb(235, 231, 216);
            historyList.Font = new Font("Segoe UI", 10F);
            historyList.ItemHeight = 38;
            historyList.IntegralHeight = false;
            historyList.HorizontalScrollbar = true;
            historyList.SelectedIndexChanged += delegate {
                if (historyList.SelectedItem == null) return;
                string entry = historyList.SelectedItem.ToString();
                int equals = entry.LastIndexOf('=');
                double result;
                if (equals >= 0 && Double.TryParse(entry.Substring(equals + 1).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out result))
                {
                    current = Format(result); pendingOperator = null; hasAccumulator = false; startNewNumber = true;
                    expressionLabel.Text = "Resultado do histórico"; UpdateDisplay(); Celebrate();
                }
            };
            historyPanel.Controls.Add(historyList);

            Label historyHint = new Label();
            historyHint.SetBounds(18, 478, 104, 60);
            historyHint.Text = "TOQUE EM UMA\nCONTA PARA\nREUTILIZAR";
            historyHint.ForeColor = Color.FromArgb(133, 157, 164);
            historyHint.Font = new Font("Segoe UI", 7.5F, FontStyle.Bold);
            historyPanel.Controls.Add(historyHint);

            mascot = new VikingMascot();
            mascot.SetBounds(130, 366, 168, 188);
            historyPanel.Controls.Add(mascot);

            string[,] keys = {
                { "MC", "MR", "M+", "M−" },
                { "C", "CE", "⌫", "%" },
                { "√x", "x²", "1/x", "÷" },
                { "7", "8", "9", "×" },
                { "4", "5", "6", "−" },
                { "1", "2", "3", "+" },
                { "±", "0", ".", "=" }
            };

            int x0 = 24, y0 = 252, w = 124, h = 54, gap = 8;
            for (int row = 0; row < 7; row++)
            {
                for (int col = 0; col < 4; col++)
                {
                    string key = keys[row, col];
                    RoundButton button = new RoundButton();
                    button.Text = key;
                    button.CornerRadius = 16;
                    button.SetBounds(x0 + col * (w + gap), y0 + row * (h + gap), w, h);
                    float fontSize = key.Length > 2 ? 11F : key.Length > 1 ? 15F : 19F;
                    button.Font = new Font("Segoe UI Semibold", fontSize + (key.Length == 1 ? 1F : 0F), FontStyle.Bold);
                    button.ForeColor = Color.FromArgb(243, 237, 219);
                    button.BackColor = KeyColor(key);
                    button.Cursor = Cursors.Hand;
                    button.TabStop = false;
                    button.Click += delegate { HandleKey(key); };
                    calculatorPage.Controls.Add(button);
                }
            }
            backdrop.SendToBack();
            audioTempDirectory = Path.Combine(Path.GetTempPath(), "RunasCalculator-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(audioTempDirectory);
            musicPlayer = LoadPlayer("runas_ambience.wav", "ambience.wav", 0.14);
            shoutPlayer = LoadPlayer("viking_shout.mp3", "battle-shout.mp3", 0.72);
            if (musicPlayer != null)
            {
                musicPlayer.MediaOpened += delegate { if (musicEnabled) musicPlayer.Play(); };
                musicPlayer.MediaEnded += delegate { if (musicEnabled) { musicPlayer.Position = TimeSpan.Zero; musicPlayer.Play(); } };
            }
            if (shoutPlayer != null)
            {
                shoutPlayer.MediaOpened += delegate { shoutReady = true; if (shoutQueued && effectsEnabled) { shoutQueued = false; PlayShout(); } };
            }
            FormClosed += delegate
            {
                if (musicPlayer != null) musicPlayer.Close();
                if (shoutPlayer != null) shoutPlayer.Close();
                if (updateCheckWorker != null) updateCheckWorker.Dispose();
                if (updateDownloadWorker != null) updateDownloadWorker.Dispose();
                try { Directory.Delete(audioTempDirectory, true); } catch { }
            };
            Shown += delegate
            {
                if (UpdateManager.ShouldCheckOnStartup()) CheckForUpdates(false);
            };
        }

        private void CheckForUpdates(bool manual)
        {
            if (manual) manualUpdateCheck = true;
            if (updateCheckWorker.IsBusy)
            {
                updateButton.Text = "VERIFICANDO…";
                updateButton.Enabled = false;
                return;
            }
            updateButton.Text = "VERIFICANDO…";
            updateButton.Enabled = false;
            updateCheckWorker.RunWorkerAsync();
        }

        private void CheckForUpdateInBackground(object sender, DoWorkEventArgs e)
        {
            e.Result = UpdateManager.CheckLatest();
        }

        private void UpdateCheckCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            if (IsDisposed || Disposing) return;
            updateButton.Enabled = true;
            if (e.Error != null)
            {
                pendingUpdate = null;
                updateButton.Text = "⟳  ATUALIZAÇÕES";
                if (manualUpdateCheck)
                    MessageBox.Show(this, "Não foi possível verificar atualizações.\r\n\r\n" + e.Error.Message, "Rún · Atualizações", MessageBoxButtons.OK, MessageBoxIcon.Information);
                manualUpdateCheck = false;
                return;
            }

            UpdateCheckResult result = e.Result as UpdateCheckResult;
            bool showMessage = manualUpdateCheck;
            manualUpdateCheck = false;
            if (result == null || !String.IsNullOrEmpty(result.Error))
            {
                pendingUpdate = null;
                updateButton.Text = "⟳  ATUALIZAÇÕES";
                if (showMessage && result != null)
                    MessageBox.Show(this, result.Error, "Rún · Atualizações", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (result.IsUpdateAvailable)
            {
                pendingUpdate = result;
                updateButton.Text = "NOVA v" + result.LatestVersion;
                updateButton.Enabled = true;
                PromptToInstallUpdate();
            }
            else
            {
                pendingUpdate = null;
                updateButton.Text = "⟳  ATUALIZAÇÕES";
                if (showMessage)
                    MessageBox.Show(this, "Sua calculadora já está na versão mais recente (" + result.CurrentVersion + ").", "Rún · Atualizações", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void PromptToInstallUpdate()
        {
            if (pendingUpdate == null || !pendingUpdate.IsUpdateAvailable || updateDownloadWorker.IsBusy) return;
            DialogResult choice = MessageBox.Show(this,
                "A versão " + pendingUpdate.LatestVersion + " está disponível.\r\n\r\nDeseja baixar e instalar agora? A calculadora será fechada e reaberta ao terminar.",
                "Atualização da Rún", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            if (choice != DialogResult.Yes) return;
            updateButton.Enabled = false;
            updateButton.Text = "BAIXANDO…";
            updateDownloadWorker.RunWorkerAsync(pendingUpdate);
        }

        private void DownloadUpdateInBackground(object sender, DoWorkEventArgs e)
        {
            e.Result = UpdateManager.DownloadAndVerifyInstaller(e.Argument as UpdateCheckResult);
        }

        private void UpdateDownloadCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            if (IsDisposed || Disposing) return;
            if (e.Error != null)
            {
                updateButton.Enabled = true;
                updateButton.Text = pendingUpdate == null ? "⟳  ATUALIZAÇÕES" : "NOVA v" + pendingUpdate.LatestVersion;
                MessageBox.Show(this, "Não foi possível baixar ou validar o instalador.\r\n\r\n" + e.Error.Message, "Atualização da Rún", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                string installer = Convert.ToString(e.Result);
                string arguments = "/update " + System.Diagnostics.Process.GetCurrentProcess().Id.ToString(CultureInfo.InvariantCulture);
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(installer, arguments) { UseShellExecute = true });
                Close();
            }
            catch (Exception ex)
            {
                updateButton.Enabled = true;
                updateButton.Text = "⟳  ATUALIZAÇÕES";
                MessageBox.Show(this, "O instalador foi baixado, mas não consegui iniciá-lo.\r\n\r\n" + ex.Message, "Atualização da Rún", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private System.Windows.Media.MediaPlayer LoadPlayer(string resourceName, string fileName, double volume)
        {
            try
            {
                using (Stream source = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
                {
                    if (source == null) return null;
                    string path = Path.Combine(audioTempDirectory, fileName);
                    using (FileStream destination = File.Create(path)) source.CopyTo(destination);
                    System.Windows.Media.MediaPlayer player = new System.Windows.Media.MediaPlayer();
                    player.Volume = volume;
                    player.Open(new Uri(path, UriKind.Absolute));
                    return player;
                }
            }
            catch { return null; }
        }

        private void Celebrate()
        {
            mascot.Celebrate();
            if (effectsEnabled && shoutPlayer != null)
            {
                if (shoutReady) PlayShout();
                else shoutQueued = true;
            }
        }

        private void PlayShout()
        {
            if (shoutPlayer == null) return;
            shoutPlayer.Stop();
            shoutPlayer.Position = TimeSpan.Zero;
            shoutPlayer.Play();
        }

        private Color KeyColor(string key)
        {
            if (key == "=") return Color.FromArgb(170, 112, 53);
            if (key == "÷" || key == "×" || key == "−" || key == "+") return Color.FromArgb(48, 71, 76);
            if (key == "C" || key == "CE" || key == "⌫" || key == "%" || key == "±") return Color.FromArgb(41, 58, 64);
            if (key == "MC" || key == "MR" || key == "M+" || key == "M−") return Color.FromArgb(69, 61, 48);
            if (key == "√x" || key == "x²" || key == "1/x") return Color.FromArgb(40, 64, 69);
            return Color.FromArgb(29, 48, 56);
        }

        internal static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private void BeginWindowDrag(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            ReleaseCapture();
            SendMessage(Handle, 0xA1, new IntPtr(2), IntPtr.Zero);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                parameters.ClassStyle |= 0x00020000;
                return parameters;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            using (GraphicsPath rounded = RoundedRectangle(new Rectangle(0, 0, Width, Height), 11))
                Region = new Region(rounded);
        }

        private void SelectCalculatorPage()
        {
            ShowPage(calculatorPage, calculatorTabButton, calculatorTabUnderline);
        }

        private void SelectCryptoPage()
        {
            ShowPage(cryptoPage, cryptoTabButton, cryptoTabUnderline);
            RefreshCryptoMarkets();
        }

        private void SelectInterestPage()
        {
            ShowPage(interestPage, interestTabButton, interestTabUnderline);
        }

        private void SelectGoalPage()
        {
            ShowPage(goalPage, goalTabButton, goalTabUnderline);
        }

        private void SelectLoanPage()
        {
            ShowPage(loanPage, loanTabButton, loanTabUnderline);
        }

        private void SelectCurrencyPage()
        {
            ShowPage(currencyPage, currencyTabButton, currencyTabUnderline);
            currencyPage.EnsureQuote();
        }

        private void SelectMeasurePage()
        {
            ShowPage(measurementPage, measureTabButton, measureTabUnderline);
        }

        private void SelectRetirementPage()
        {
            ShowPage(retirementPage, retirementTabButton, retirementTabUnderline);
        }

        private void SelectFinanceToolsPage()
        {
            ShowPage(financeToolsPage, financeToolsTabButton, financeToolsTabUnderline);
        }

        private void ShowPage(Control activePage, Button activeTab, Panel activeUnderline)
        {
            bool pageChanged = !Object.ReferenceEquals(selectedPage, activePage);
            selectedPage = activePage;
            calculatorPage.Visible = Object.ReferenceEquals(activePage, calculatorPage);
            cryptoPage.Visible = Object.ReferenceEquals(activePage, cryptoPage);
            interestPage.Visible = Object.ReferenceEquals(activePage, interestPage);
            goalPage.Visible = Object.ReferenceEquals(activePage, goalPage);
            loanPage.Visible = Object.ReferenceEquals(activePage, loanPage);
            currencyPage.Visible = Object.ReferenceEquals(activePage, currencyPage);
            measurementPage.Visible = Object.ReferenceEquals(activePage, measurementPage);
            retirementPage.Visible = Object.ReferenceEquals(activePage, retirementPage);
            financeToolsPage.Visible = Object.ReferenceEquals(activePage, financeToolsPage);
            activePage.BringToFront();

            Button[] tabs = new Button[] { calculatorTabButton, cryptoTabButton, interestTabButton, goalTabButton, loanTabButton, currencyTabButton, measureTabButton, retirementTabButton, financeToolsTabButton };
            Panel[] underlines = new Panel[] { calculatorTabUnderline, cryptoTabUnderline, interestTabUnderline, goalTabUnderline, loanTabUnderline, currencyTabUnderline, measureTabUnderline, retirementTabUnderline, financeToolsTabUnderline };
            for (int i = 0; i < tabs.Length; i++)
            {
                bool selected = Object.ReferenceEquals(tabs[i], activeTab);
                tabs[i].BackColor = selected ? Color.FromArgb(23, 38, 47) : Color.FromArgb(13, 22, 30);
                tabs[i].ForeColor = selected ? Color.FromArgb(239, 204, 139) : Color.FromArgb(151, 170, 173);
                tabs[i].FlatAppearance.MouseOverBackColor = selected ? Color.FromArgb(32, 49, 57) : Color.FromArgb(25, 38, 45);
                underlines[i].BackColor = Object.ReferenceEquals(underlines[i], activeUnderline)
                    ? Color.FromArgb(190, 137, 76)
                    : Color.FromArgb(13, 22, 30);
                if (!Object.ReferenceEquals(underlines[i], activeUnderline))
                {
                    underlines[i].Left = tabs[i].Left;
                    underlines[i].Width = tabs[i].Width;
                }
            }

            pageTransitionTimer.Stop();
            if (pageChanged)
            {
                transitionPage = activePage;
                transitionUnderline = activeUnderline;
                transitionTab = activeTab;
                transitionFrame = 0;
                activePage.Left = 30;
                activeUnderline.Left = activeTab.Left + activeTab.Width / 2;
                activeUnderline.Width = 0;
                pageTransitionTimer.Start();
            }
            else
            {
                activePage.Left = 14;
                activeUnderline.Left = activeTab.Left;
                activeUnderline.Width = activeTab.Width;
            }
        }

        private void AnimatePageTransition(object sender, EventArgs e)
        {
            if (transitionPage == null || transitionUnderline == null || transitionTab == null)
            {
                pageTransitionTimer.Stop();
                return;
            }

            transitionFrame++;
            double progress = Math.Min(1.0, transitionFrame / 11.0);
            double eased = 1.0 - Math.Pow(1.0 - progress, 3.0);
            transitionPage.Left = 14 + (int)Math.Round((1.0 - eased) * 16.0);
            int underlineWidth = (int)Math.Round(transitionTab.Width * eased);
            transitionUnderline.Width = underlineWidth;
            transitionUnderline.Left = transitionTab.Left + (transitionTab.Width - underlineWidth) / 2;

            if (progress >= 1.0)
            {
                transitionPage.Left = 14;
                transitionUnderline.Left = transitionTab.Left;
                transitionUnderline.Width = transitionTab.Width;
                transitionPage = null;
                transitionUnderline = null;
                transitionTab = null;
                pageTransitionTimer.Stop();
            }
        }

        private void RefreshCryptoMarkets()
        {
            if (cryptoWorker.IsBusy) return;
            if (String.IsNullOrEmpty(activeCoinId))
            {
                cryptoStatus.Text = "Pesquise uma moeda para comparar os mercados em reais.";
                return;
            }
            if (DateTime.Now < cryptoRetryNotBefore)
            {
                int seconds = Math.Max(1, (int)Math.Ceiling((cryptoRetryNotBefore - DateTime.Now).TotalSeconds));
                cryptoStatus.Text = "A fonte pediu uma pausa. Tente novamente em " + seconds.ToString(CultureInfo.InvariantCulture) + " s.";
                return;
            }
            cryptoRefreshButton.Enabled = false;
            cryptoMarketsButton.Enabled = false;
            cryptoStatus.Text = "Atualizando mercados de " + activeCoinName + "…";
            cryptoWorker.RunWorkerAsync(new CryptoWorkerInput
            {
                IsSearch = false,
                CoinId = activeCoinId,
                CoinName = activeCoinName,
                CoinSymbol = activeCoinSymbol
            });
        }

        private void SearchCryptoCoins()
        {
            string query = cryptoSearchBox.Text.Trim();
            string placeholder = cryptoSearchBox.Tag as string;
            if (String.IsNullOrWhiteSpace(query) || String.Equals(query, placeholder, StringComparison.Ordinal))
            {
                cryptoStatus.Text = "Digite o nome ou a sigla de uma criptomoeda.";
                return;
            }
            if (query.Length < 2)
            {
                cryptoStatus.Text = "Digite pelo menos 2 caracteres para pesquisar.";
                return;
            }
            if (cryptoWorker.IsBusy) return;

            activeCoinId = null;
            cryptoGrid.Rows.Clear();
            cryptoUsePriceButton.Enabled = false;
            List<CoinPaprikaCoin> cached;
            if (cryptoSearchCache.TryGetValue(query, out cached))
            {
                ShowCryptoSearchResults(query, cached);
                return;
            }
            if (DateTime.Now < cryptoRetryNotBefore)
            {
                int seconds = Math.Max(1, (int)Math.Ceiling((cryptoRetryNotBefore - DateTime.Now).TotalSeconds));
                cryptoStatus.Text = "A fonte pediu uma pausa. Tente novamente em " + seconds.ToString(CultureInfo.InvariantCulture) + " s.";
                return;
            }

            cryptoSearchButton.Enabled = false;
            cryptoMarketsButton.Enabled = false;
            cryptoStatus.Text = "Pesquisando moedas…";
            cryptoWorker.RunWorkerAsync(new CryptoWorkerInput { IsSearch = true, Query = query });
        }

        private void ShowCryptoSearchResults(string query, List<CoinPaprikaCoin> coins)
        {
            cryptoCoinCombo.BeginUpdate();
            cryptoCoinCombo.Items.Clear();
            if (coins != null)
            {
                foreach (CoinPaprikaCoin coin in coins)
                    cryptoCoinCombo.Items.Add(coin);
            }
            cryptoCoinCombo.EndUpdate();
            cryptoCoinCombo.Enabled = cryptoCoinCombo.Items.Count > 0;
            cryptoMarketsButton.Enabled = cryptoCoinCombo.Items.Count > 0;

            if (cryptoCoinCombo.Items.Count == 0)
            {
                cryptoStatus.Text = "Nenhuma moeda encontrada para “" + query + "”.";
                return;
            }

            cryptoCoinCombo.SelectedIndex = 0;
            if (cryptoCoinCombo.Items.Count == 1)
            {
                LoadSelectedCoinMarkets();
            }
            else
            {
                cryptoStatus.Text = cryptoCoinCombo.Items.Count.ToString(CultureInfo.InvariantCulture) +
                    " resultados. Escolha a moeda certa e clique em Ver mercados.";
            }
        }

        private void LoadSelectedCoinMarkets()
        {
            CoinPaprikaCoin coin = cryptoCoinCombo.SelectedItem as CoinPaprikaCoin;
            if (coin == null) return;
            activeCoinId = coin.Id;
            activeCoinName = coin.Name;
            activeCoinSymbol = coin.Symbol;
            RefreshCryptoMarkets();
        }

        private static List<CoinPaprikaCoin> DownloadCryptoCoins(string query)
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            string url = "https://api.coinpaprika.com/v1/search/?q=" + Uri.EscapeDataString(query) + "&c=currencies&limit=20";
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "GET";
            request.Accept = "application/json";
            request.UserAgent = "RunasCalculator/1.3";
            request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            request.Timeout = 15000;
            request.ReadWriteTimeout = 15000;

            using (WebResponse response = request.GetResponse())
            using (Stream stream = response.GetResponseStream())
            {
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(CoinPaprikaSearchResponse));
                CoinPaprikaSearchResponse result = serializer.ReadObject(stream) as CoinPaprikaSearchResponse;
                List<CoinPaprikaCoin> coins = result == null || result.Currencies == null
                    ? new List<CoinPaprikaCoin>()
                    : result.Currencies;
                coins.RemoveAll(delegate(CoinPaprikaCoin coin) { return coin == null || !coin.IsActive; });
                return coins;
            }
        }

        private static CryptoMarketsResult DownloadCryptoMarkets(string coinId, string coinName, string coinSymbol)
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            string url = "https://api.coinpaprika.com/v1/coins/" + Uri.EscapeDataString(coinId) + "/markets?quotes=BRL";
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "GET";
            request.Accept = "application/json";
            request.UserAgent = "RunasCalculator/1.3";
            request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            request.Timeout = 20000;
            request.ReadWriteTimeout = 20000;

            using (WebResponse response = request.GetResponse())
            using (Stream stream = response.GetResponseStream())
            {
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(List<CoinPaprikaMarket>));
                List<CoinPaprikaMarket> markets = serializer.ReadObject(stream) as List<CoinPaprikaMarket>;
                List<CryptoMarketItem> items = new List<CryptoMarketItem>();
                if (markets != null)
                {
                    foreach (CoinPaprikaMarket market in markets)
                    {
                        if (market == null || !String.Equals(market.Category, "Spot", StringComparison.OrdinalIgnoreCase) || market.Outlier)
                            continue;

                        if (market.Quotes == null || market.Quotes.BRL == null || !market.Quotes.BRL.Price.HasValue)
                            continue;

                        items.Add(new CryptoMarketItem
                        {
                            Name = coinName,
                            Symbol = coinSymbol,
                            ExchangeName = market.ExchangeName,
                            Pair = market.Pair,
                            CurrentPrice = market.Quotes.BRL.Price,
                            Volume24h = market.Quotes.BRL.Volume24h,
                            LastUpdated = market.LastUpdated
                        });
                    }
                }

                items.Sort(delegate(CryptoMarketItem left, CryptoMarketItem right)
                {
                    return (right.Volume24h ?? 0d).CompareTo(left.Volume24h ?? 0d);
                });
                if (items.Count > 12) items.RemoveRange(12, items.Count - 12);
                return new CryptoMarketsResult { CoinName = coinName, CoinSymbol = coinSymbol, Markets = items };
            }
        }

        private static string FormatMarketTimestamp(string timestamp, CultureInfo culture)
        {
            DateTime updated;
            if (DateTime.TryParse(timestamp, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out updated))
                return updated.ToLocalTime().ToString("HH:mm", culture);
            return "—";
        }

        private void CryptoWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            cryptoSearchButton.Enabled = true;
            cryptoRefreshButton.Enabled = true;
            cryptoMarketsButton.Enabled = cryptoCoinCombo.SelectedItem is CoinPaprikaCoin;

            if (e.Error != null)
            {
                WebException webError = e.Error as WebException;
                HttpWebResponse httpResponse = webError == null ? null : webError.Response as HttpWebResponse;
                if (httpResponse != null && (int)httpResponse.StatusCode == 429)
                {
                    int retrySeconds = 60;
                    int headerSeconds;
                    if (Int32.TryParse(httpResponse.Headers["Retry-After"], NumberStyles.Integer, CultureInfo.InvariantCulture, out headerSeconds) && headerSeconds > 0)
                        retrySeconds = headerSeconds;
                    cryptoRetryNotBefore = DateTime.Now.AddSeconds(retrySeconds);
                    cryptoStatus.Text = "A fonte pediu uma pausa. Nova tentativa em " + retrySeconds.ToString(CultureInfo.InvariantCulture) + " s.";
                }
                else if (httpResponse != null && (int)httpResponse.StatusCode == 402)
                {
                    cryptoRetryNotBefore = DateTime.Now.AddHours(24);
                    cryptoStatus.Text = "A quota mensal gratuita da fonte foi atingida. Tente novamente mais tarde.";
                }
                else if (httpResponse != null && (int)httpResponse.StatusCode == 404)
                {
                    cryptoStatus.Text = "Não encontrei mercados para essa moeda.";
                }
                else
                {
                    cryptoStatus.Text = "Não consegui atualizar. Confira a conexão e tente novamente.";
                }
                if (httpResponse != null) httpResponse.Close();
                return;
            }

            CryptoCoinSearchResult searchResult = e.Result as CryptoCoinSearchResult;
            if (searchResult != null)
            {
                cryptoRetryNotBefore = DateTime.MinValue;
                cryptoSearchCache[searchResult.Query] = searchResult.Coins ?? new List<CoinPaprikaCoin>();
                ShowCryptoSearchResults(searchResult.Query, searchResult.Coins);
                return;
            }

            CryptoMarketsResult marketResult = e.Result as CryptoMarketsResult;
            if (marketResult == null || marketResult.Markets == null || marketResult.Markets.Count == 0)
            {
                cryptoGrid.Rows.Clear();
                UpdateCryptoUseButton();
                cryptoStatus.Text = "Não encontrei mercados spot para " + (activeCoinName ?? "essa moeda") + ".";
                return;
            }

            cryptoRetryNotBefore = DateTime.MinValue;
            cryptoGrid.Rows.Clear();
            CultureInfo br = CultureInfo.GetCultureInfo("pt-BR");
            int rank = 1;
            foreach (CryptoMarketItem item in marketResult.Markets)
            {
                string price = item.CurrentPrice.HasValue ? FormatCryptoPrice(item.CurrentPrice.Value, br) : "—";
                string volume = item.Volume24h.HasValue ? item.Volume24h.Value.ToString("C0", br) : "—";
                string updated = FormatMarketTimestamp(item.LastUpdated, br);
                int rowIndex = cryptoGrid.Rows.Add(rank.ToString(br), item.ExchangeName ?? "—", item.Pair ?? "—", price, volume, updated);
                cryptoGrid.Rows[rowIndex].Tag = item;
                cryptoGrid.Rows[rowIndex].Cells[0].Style.ForeColor = Color.FromArgb(202, 168, 114);
                rank++;
            }

            UpdateCryptoUseButton();
            cryptoStatus.Text = "Última consulta: " + DateTime.Now.ToString("HH:mm:ss", br) + "  ·  " +
                marketResult.Markets.Count.ToString(br) + " mercados spot de " + marketResult.CoinName + " em BRL.";
        }

        private CryptoMarketItem GetSelectedCryptoItem()
        {
            if (cryptoGrid.SelectedRows.Count == 0) return null;
            return cryptoGrid.SelectedRows[0].Tag as CryptoMarketItem;
        }

        private void UpdateCryptoUseButton()
        {
            CryptoMarketItem item = GetSelectedCryptoItem();
            cryptoUsePriceButton.Enabled = item != null && item.CurrentPrice.HasValue;
        }

        private void UseSelectedCryptoPrice()
        {
            CryptoMarketItem item = GetSelectedCryptoItem();
            if (item == null || !item.CurrentPrice.HasValue) return;

            current = Format(item.CurrentPrice.Value);
            accumulator = 0;
            pendingOperator = null;
            hasAccumulator = false;
            startNewNumber = true;
            expressionLabel.Text = (item.Name ?? "Criptomoeda") + " (" + (item.Symbol ?? "").ToUpperInvariant() + ") · " +
                (item.ExchangeName ?? "Mercado") + " · Cotação em R$";
            UpdateDisplay();
            SelectCalculatorPage();
        }

        private static string FormatCryptoPrice(double value, CultureInfo culture)
        {
            string format = Math.Abs(value) < 1.0 ? "R$ #,##0.########" : "R$ #,##0.00";
            return value.ToString(format, culture);
        }

        private void HandleKeyDown(object sender, KeyEventArgs e)
        {
            if (!calculatorPage.Visible) return;
            if (e.Control && e.KeyCode == Keys.C) CopyCurrentValue();
            else if (e.Control && e.KeyCode == Keys.V) PasteNumber();
            else if (e.KeyCode >= Keys.D0 && e.KeyCode <= Keys.D9 && !e.Shift) HandleKey(((int)e.KeyCode - (int)Keys.D0).ToString(CultureInfo.InvariantCulture));
            else if (e.KeyCode >= Keys.NumPad0 && e.KeyCode <= Keys.NumPad9) HandleKey(((int)e.KeyCode - (int)Keys.NumPad0).ToString(CultureInfo.InvariantCulture));
            else if (e.KeyCode == Keys.Decimal || e.KeyCode == Keys.OemPeriod) HandleKey(".");
            else if (e.KeyCode == Keys.Add || e.KeyCode == Keys.Oemplus) HandleKey("+");
            else if (e.KeyCode == Keys.Subtract || e.KeyCode == Keys.OemMinus) HandleKey("−");
            else if (e.KeyCode == Keys.Multiply) HandleKey("×");
            else if (e.KeyCode == Keys.Divide || e.KeyCode == Keys.Oem2) HandleKey("÷");
            else if (e.KeyCode == Keys.Enter) HandleKey("=");
            else if (e.KeyCode == Keys.Back) HandleKey("⌫");
            else if (e.KeyCode == Keys.Delete) HandleKey("CE");
            else if (e.KeyCode == Keys.Escape) HandleKey("C");
            else return;
            e.Handled = true;
            e.SuppressKeyPress = true;
        }

        private void CopyCurrentValue()
        {
            if (current == "Erro") return;
            try { Clipboard.SetText(current); } catch { }
        }

        private void PasteNumber()
        {
            string pasted;
            try
            {
                if (!Clipboard.ContainsText()) return;
                pasted = Clipboard.GetText().Trim().Replace('−', '-');
            }
            catch { return; }

            if (pasted.Length == 0) return;
            if (pasted.IndexOf(',') >= 0 && pasted.IndexOf('.') >= 0)
            {
                int decimalSeparator = Math.Max(pasted.LastIndexOf(','), pasted.LastIndexOf('.'));
                char separator = pasted[decimalSeparator];
                pasted = pasted.Replace(separator == ',' ? "." : ",", "");
                if (separator == ',') pasted = pasted.Replace(',', '.');
            }
            else if (pasted.IndexOf(',') >= 0) pasted = pasted.Replace(',', '.');

            double value;
            if (!Double.TryParse(pasted, NumberStyles.Float, CultureInfo.InvariantCulture, out value) || Double.IsNaN(value) || Double.IsInfinity(value)) return;

            current = Format(value);
            startNewNumber = false;
            UpdateDisplay();
        }

        private void HandleKey(string key)
        {
            if (key == "C") { Clear(); return; }
            if (key == "CE") { current = "0"; startNewNumber = true; UpdateDisplay(); return; }
            if (key == "MC") { memory = 0; memoryLabel.Visible = false; return; }
            if (key == "MR") { current = Format(memory); startNewNumber = true; UpdateDisplay(); return; }
            if (key == "M+" || key == "M−")
            {
                double memoryValue;
                if (TryCurrent(out memoryValue))
                {
                    memory += key == "M+" ? memoryValue : -memoryValue;
                    memoryLabel.Visible = true;
                }
                return;
            }
            if (key == "⌫")
            {
                if (startNewNumber) return;
                current = current.Length <= 1 || (current.Length == 2 && current[0] == '-') ? "0" : current.Substring(0, current.Length - 1);
                UpdateDisplay(); return;
            }
            if (key == "±")
            {
                if (current != "0") current = current.StartsWith("-", StringComparison.Ordinal) ? current.Substring(1) : "-" + current;
                UpdateDisplay(); return;
            }
            if (key == "%")
            {
                double value;
                if (TryCurrent(out value)) { current = Format(value / 100.0); startNewNumber = true; UpdateDisplay(); }
                return;
            }
            if (key == "√x" || key == "x²" || key == "1/x")
            {
                double value;
                if (!TryCurrent(out value)) return;
                if (key == "√x" && value < 0) { ShowError(); return; }
                if (key == "1/x" && value == 0) { ShowError(); return; }
                if (key == "√x") value = Math.Sqrt(value);
                else if (key == "x²") value *= value;
                else value = 1.0 / value;
                if (Double.IsNaN(value) || Double.IsInfinity(value)) { ShowError(); return; }
                expressionLabel.Text = key == "√x" ? "√(" + current + ")" : key == "x²" ? current + "²" : "1 ÷ " + current;
                current = Format(value); startNewNumber = true; UpdateDisplay(); return;
            }
            if (key == ".")
            {
                if (startNewNumber) { current = "0."; startNewNumber = false; }
                else if (!current.Contains(".")) current += ".";
                UpdateDisplay(); return;
            }
            if (IsDigit(key))
            {
                if (startNewNumber || current == "0") { current = key; startNewNumber = false; }
                else if (current.Length < 16) current += key;
                UpdateDisplay(); return;
            }
            if (IsOperator(key))
            {
                double value;
                if (!TryCurrent(out value)) return;
                if (pendingOperator != null && !startNewNumber)
                {
                    if (!Apply(value)) return;
                    current = Format(accumulator);
                }
                else accumulator = value;
                hasAccumulator = true;
                pendingOperator = key;
                startNewNumber = true;
                expressionLabel.Text = current + " " + key;
                UpdateDisplay(); return;
            }
            if (key == "=")
            {
                double value;
                if (pendingOperator == null || !TryCurrent(out value) || !hasAccumulator) return;
                double left = accumulator;
                if (!Apply(value)) return;
                string calculation = Format(left) + " " + pendingOperator + " " + Format(value) + " = " + Format(accumulator);
                expressionLabel.Text = Format(left) + " " + pendingOperator + " " + Format(value) + " =";
                historyList.Items.Add(calculation);
                historyList.TopIndex = historyList.Items.Count - 1;
                current = Format(accumulator);
                pendingOperator = null;
                hasAccumulator = false;
                startNewNumber = true;
                UpdateDisplay();
                Celebrate();
            }
        }

        private bool Apply(double right)
        {
            if (pendingOperator == "+") accumulator += right;
            else if (pendingOperator == "−") accumulator -= right;
            else if (pendingOperator == "×") accumulator *= right;
            else if (pendingOperator == "÷")
            {
                if (right == 0) { current = "Erro"; pendingOperator = null; hasAccumulator = false; startNewNumber = true; UpdateDisplay(); return false; }
                accumulator /= right;
            }
            if (Double.IsNaN(accumulator) || Double.IsInfinity(accumulator))
            {
                current = "Erro"; pendingOperator = null; hasAccumulator = false; startNewNumber = true; UpdateDisplay(); return false;
            }
            return true;
        }

        private void Clear()
        {
            current = "0"; accumulator = 0; pendingOperator = null; startNewNumber = true; hasAccumulator = false;
            expressionLabel.Text = ""; UpdateDisplay();
        }

        private void ShowError()
        {
            current = "Erro"; pendingOperator = null; hasAccumulator = false; startNewNumber = true;
            expressionLabel.Text = "Operação inválida"; UpdateDisplay();
        }

        private bool TryCurrent(out double value)
        {
            return Double.TryParse(current, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        private string Format(double value)
        {
            if (Math.Abs(value) < 0.000000000000001) value = 0;
            return value.ToString("G12", CultureInfo.InvariantCulture);
        }

        private bool IsDigit(string key) { return key.Length == 1 && key[0] >= '0' && key[0] <= '9'; }
        private bool IsOperator(string key) { return key == "+" || key == "−" || key == "×" || key == "÷"; }

        private void UpdateDisplay()
        {
            displayLabel.Text = current;
            displayLabel.Font = new Font("Georgia", current.Length > 11 ? 25F : current.Length > 8 ? 29F : 36F, FontStyle.Bold);
            ((SmoothValueLabel)displayLabel).Pulse();
        }

        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    [DataContract]
    internal sealed class CoinPaprikaSearchResponse
    {
        [DataMember(Name = "currencies")]
        public List<CoinPaprikaCoin> Currencies { get; set; }
    }

    [DataContract]
    internal sealed class CoinPaprikaCoin
    {
        [DataMember(Name = "id")]
        public string Id { get; set; }

        [DataMember(Name = "name")]
        public string Name { get; set; }

        [DataMember(Name = "symbol")]
        public string Symbol { get; set; }

        [DataMember(Name = "rank")]
        public int Rank { get; set; }

        [DataMember(Name = "is_active")]
        public bool IsActive { get; set; }

        public override string ToString()
        {
            return Name + " (" + Symbol + ")";
        }
    }

    [DataContract]
    internal sealed class CoinPaprikaMarket
    {
        [DataMember(Name = "exchange_name")]
        public string ExchangeName { get; set; }

        [DataMember(Name = "pair")]
        public string Pair { get; set; }

        [DataMember(Name = "category")]
        public string Category { get; set; }

        [DataMember(Name = "outlier")]
        public bool Outlier { get; set; }

        [DataMember(Name = "quotes")]
        public CoinPaprikaQuotes Quotes { get; set; }

        [DataMember(Name = "last_updated")]
        public string LastUpdated { get; set; }
    }

    [DataContract]
    internal sealed class CoinPaprikaQuotes
    {
        [DataMember(Name = "BRL")]
        public CoinPaprikaQuote BRL { get; set; }
    }

    [DataContract]
    internal sealed class CoinPaprikaQuote
    {
        [DataMember(Name = "price")]
        public double? Price { get; set; }

        [DataMember(Name = "volume_24h")]
        public double? Volume24h { get; set; }
    }

    internal sealed class CryptoWorkerInput
    {
        public bool IsSearch { get; set; }
        public string Query { get; set; }
        public string CoinId { get; set; }
        public string CoinName { get; set; }
        public string CoinSymbol { get; set; }
    }

    internal sealed class CryptoCoinSearchResult
    {
        public string Query { get; set; }
        public List<CoinPaprikaCoin> Coins { get; set; }
    }

    internal sealed class CryptoMarketsResult
    {
        public string CoinName { get; set; }
        public string CoinSymbol { get; set; }
        public List<CryptoMarketItem> Markets { get; set; }
    }

    internal sealed class CryptoMarketItem
    {
        public string Name { get; set; }
        public string Symbol { get; set; }
        public string ExchangeName { get; set; }
        public string Pair { get; set; }
        public double? CurrentPrice { get; set; }
        public double? Volume24h { get; set; }
        public string LastUpdated { get; set; }
    }

    internal sealed class CompoundInterestPage : Panel
    {
        private readonly TextBox initialAmountBox;
        private readonly TextBox monthlyDepositBox;
        private readonly TextBox rateBox;
        private readonly ComboBox rateBasisBox;
        private readonly TextBox durationBox;
        private readonly ComboBox durationUnitBox;
        private readonly DataGridView scheduleGrid;
        private readonly Label finalAmountLabel;
        private readonly Label investedAmountLabel;
        private readonly Label interestAmountLabel;
        private readonly Label returnAmountLabel;
        private readonly Label statusLabel;

        private static readonly CultureInfo Brazilian = CultureInfo.GetCultureInfo("pt-BR");

        public CompoundInterestPage()
        {
            DoubleBuffered = true;
            BackColor = Color.FromArgb(13, 22, 30);

            Label title = new Label();
            title.SetBounds(28, 24, 600, 38);
            title.Text = "JUROS COMPOSTOS";
            title.ForeColor = Color.FromArgb(239, 204, 139);
            title.Font = new Font("Georgia", 17F, FontStyle.Bold);
            Controls.Add(title);

            Label subtitle = new Label();
            subtitle.SetBounds(30, 63, 820, 24);
            subtitle.Text = "Simule o crescimento do seu investimento com aportes mensais.";
            subtitle.ForeColor = Color.FromArgb(160, 178, 179);
            subtitle.Font = new Font("Segoe UI", 9F);
            Controls.Add(subtitle);

            Panel inputCard = new RoundedPanel();
            inputCard.SetBounds(28, 104, 300, 520);
            inputCard.BackColor = Color.FromArgb(23, 38, 47);
            Controls.Add(inputCard);

            Label inputTitle = new Label();
            inputTitle.SetBounds(20, 18, 260, 24);
            inputTitle.Text = "DADOS DO INVESTIMENTO";
            inputTitle.ForeColor = Color.FromArgb(239, 204, 139);
            inputTitle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            inputCard.Controls.Add(inputTitle);

            AddInputLabel(inputCard, "VALOR INICIAL (R$)", 20, 58);
            initialAmountBox = CreateInput("10000");
            FinanceUi.FormatMoneyInput(initialAmountBox);
            initialAmountBox.SetBounds(20, 80, 260, 34);
            inputCard.Controls.Add(initialAmountBox);

            AddInputLabel(inputCard, "APORTE MENSAL (R$)", 20, 128);
            monthlyDepositBox = CreateInput("500");
            FinanceUi.FormatMoneyInput(monthlyDepositBox);
            monthlyDepositBox.SetBounds(20, 150, 260, 34);
            inputCard.Controls.Add(monthlyDepositBox);

            AddInputLabel(inputCard, "TAXA EFETIVA (%)", 20, 198);
            rateBox = CreateInput("1");
            rateBox.SetBounds(20, 220, 142, 34);
            inputCard.Controls.Add(rateBox);

            rateBasisBox = CreateCombo(new string[] { "Ao mês", "Ao ano" });
            rateBasisBox.SetBounds(170, 220, 110, 34);
            inputCard.Controls.Add(rateBasisBox);

            AddInputLabel(inputCard, "PRAZO", 20, 268);
            durationBox = CreateInput("12");
            durationBox.SetBounds(20, 290, 142, 34);
            inputCard.Controls.Add(durationBox);

            durationUnitBox = CreateCombo(new string[] { "Meses", "Anos" });
            durationUnitBox.SetBounds(170, 290, 110, 34);
            inputCard.Controls.Add(durationUnitBox);

            Button calculateButton = CreateButton("Calcular", Color.FromArgb(170, 112, 53), Color.White);
            calculateButton.SetBounds(20, 352, 125, 42);
            calculateButton.Click += delegate { CalculateProjection(); };
            inputCard.Controls.Add(calculateButton);

            Button clearButton = CreateButton("Limpar", Color.FromArgb(48, 71, 76), Color.FromArgb(239, 225, 194));
            clearButton.SetBounds(155, 352, 125, 42);
            clearButton.Click += delegate { ClearProjection(); };
            inputCard.Controls.Add(clearButton);

            Label inputHint = new Label();
            inputHint.SetBounds(20, 416, 260, 70);
            inputHint.Text = "O aporte mensal entra no fim de cada mês. A taxa anual é convertida para uma taxa mensal equivalente.";
            inputHint.ForeColor = Color.FromArgb(160, 178, 179);
            inputHint.Font = new Font("Segoe UI", 8.5F);
            inputCard.Controls.Add(inputHint);

            initialAmountBox.KeyDown += InputKeyDown;
            monthlyDepositBox.KeyDown += InputKeyDown;
            rateBox.KeyDown += InputKeyDown;
            durationBox.KeyDown += InputKeyDown;

            Panel finalCard = new RoundedPanel();
            finalCard.SetBounds(350, 104, 538, 150);
            finalCard.BackColor = Color.FromArgb(39, 57, 63);
            Controls.Add(finalCard);

            Label finalCaption = new Label();
            finalCaption.SetBounds(22, 18, 300, 22);
            finalCaption.Text = "VALOR FINAL ESTIMADO";
            finalCaption.ForeColor = Color.FromArgb(239, 204, 139);
            finalCaption.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            finalCard.Controls.Add(finalCaption);

            finalAmountLabel = new SmoothValueLabel();
            finalAmountLabel.SetBounds(20, 42, 490, 58);
            finalAmountLabel.Text = "R$ 0,00";
            finalAmountLabel.ForeColor = Color.White;
            finalAmountLabel.Font = new Font("Georgia", 25F, FontStyle.Bold);
            finalCard.Controls.Add(finalAmountLabel);

            returnAmountLabel = new SmoothValueLabel();
            returnAmountLabel.SetBounds(22, 108, 490, 22);
            returnAmountLabel.Text = "Rendimento sobre os aportes: 0,00%";
            returnAmountLabel.ForeColor = Color.FromArgb(180, 201, 194);
            returnAmountLabel.Font = new Font("Segoe UI", 9F);
            finalCard.Controls.Add(returnAmountLabel);

            Panel investedCard = CreateMetricCard(350, 270, "TOTAL INVESTIDO", out investedAmountLabel);
            Controls.Add(investedCard);
            Panel interestCard = CreateMetricCard(628, 270, "JUROS ACUMULADOS", out interestAmountLabel);
            Controls.Add(interestCard);

            Label scheduleTitle = new Label();
            scheduleTitle.SetBounds(350, 390, 400, 22);
            scheduleTitle.Text = "EVOLUÇÃO MÊS A MÊS";
            scheduleTitle.ForeColor = Color.FromArgb(239, 204, 139);
            scheduleTitle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            Controls.Add(scheduleTitle);

            scheduleGrid = new DataGridView();
            scheduleGrid.SetBounds(350, 416, 538, 230);
            scheduleGrid.ReadOnly = true;
            scheduleGrid.AllowUserToAddRows = false;
            scheduleGrid.AllowUserToDeleteRows = false;
            scheduleGrid.AllowUserToResizeRows = false;
            scheduleGrid.RowHeadersVisible = false;
            scheduleGrid.MultiSelect = false;
            scheduleGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            scheduleGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            scheduleGrid.BackgroundColor = Color.FromArgb(23, 38, 47);
            scheduleGrid.BorderStyle = BorderStyle.None;
            scheduleGrid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            scheduleGrid.GridColor = Color.FromArgb(47, 65, 70);
            scheduleGrid.EnableHeadersVisualStyles = false;
            scheduleGrid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            scheduleGrid.ColumnHeadersHeight = 38;
            scheduleGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(39, 57, 63);
            scheduleGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(239, 204, 139);
            scheduleGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            scheduleGrid.DefaultCellStyle.BackColor = Color.FromArgb(23, 38, 47);
            scheduleGrid.DefaultCellStyle.ForeColor = Color.FromArgb(235, 231, 216);
            scheduleGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(48, 71, 76);
            scheduleGrid.DefaultCellStyle.SelectionForeColor = Color.White;
            scheduleGrid.DefaultCellStyle.Font = new Font("Segoe UI", 8.5F);
            scheduleGrid.DefaultCellStyle.Padding = new Padding(3, 0, 1, 0);
            scheduleGrid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(26, 43, 52);
            scheduleGrid.RowTemplate.Height = 30;
            scheduleGrid.Columns.Add("month", "MÊS");
            scheduleGrid.Columns.Add("opening", "SALDO INICIAL");
            scheduleGrid.Columns.Add("deposit", "APORTE");
            scheduleGrid.Columns.Add("interest", "JUROS");
            scheduleGrid.Columns.Add("closing", "SALDO FINAL");
            scheduleGrid.Columns[0].FillWeight = 45;
            scheduleGrid.Columns[1].FillWeight = 105;
            scheduleGrid.Columns[2].FillWeight = 85;
            scheduleGrid.Columns[3].FillWeight = 85;
            scheduleGrid.Columns[4].FillWeight = 110;
            Controls.Add(scheduleGrid);

            statusLabel = new Label();
            statusLabel.SetBounds(350, 654, 538, 24);
            statusLabel.Text = "Estimativa mensal; o resultado real depende das condições do investimento.";
            statusLabel.ForeColor = Color.FromArgb(133, 157, 164);
            statusLabel.Font = new Font("Segoe UI", 8.5F);
            Controls.Add(statusLabel);

            CalculateProjection();
        }

        private static void AddInputLabel(Control parent, string text, int x, int y)
        {
            Label label = new Label();
            label.SetBounds(x, y, 260, 20);
            label.Text = text;
            label.ForeColor = Color.FromArgb(239, 204, 139);
            label.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            parent.Controls.Add(label);
        }

        private static TextBox CreateInput(string value)
        {
            TextBox box = new RoundedTextBox();
            box.Text = value;
            box.Font = new Font("Segoe UI", 10F);
            box.TextAlign = HorizontalAlignment.Right;
            box.BackColor = Color.FromArgb(13, 22, 30);
            box.ForeColor = Color.FromArgb(235, 231, 216);
            box.BorderStyle = BorderStyle.FixedSingle;
            return box;
        }

        private static ComboBox CreateCombo(string[] items)
        {
            ComboBox combo = new RoundedComboBox();
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.FlatStyle = FlatStyle.Flat;
            combo.Font = new Font("Segoe UI", 9F);
            combo.BackColor = Color.FromArgb(13, 22, 30);
            combo.ForeColor = Color.FromArgb(235, 231, 216);
            combo.Items.AddRange(items);
            combo.SelectedIndex = 0;
            return combo;
        }

        private static Button CreateButton(string text, Color backColor, Color foreColor)
        {
            RoundButton button = new RoundButton();
            button.CornerRadius = 12;
            button.Text = text;
            button.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            button.BackColor = backColor;
            button.ForeColor = foreColor;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.Cursor = Cursors.Hand;
            return button;
        }

        private static Panel CreateMetricCard(int x, int y, string caption, out Label valueLabel)
        {
            Panel card = new RoundedPanel();
            card.SetBounds(x, y, 260, 105);
            card.BackColor = Color.FromArgb(23, 38, 47);
            Label label = new Label();
            label.SetBounds(16, 14, 230, 20);
            label.Text = caption;
            label.ForeColor = Color.FromArgb(160, 178, 179);
            label.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            card.Controls.Add(label);

            valueLabel = new SmoothValueLabel();
            valueLabel.SetBounds(15, 39, 232, 48);
            valueLabel.Text = "R$ 0,00";
            valueLabel.ForeColor = Color.White;
            valueLabel.Font = new Font("Georgia", 17F, FontStyle.Bold);
            card.Controls.Add(valueLabel);
            return card;
        }

        private void InputKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                CalculateProjection();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void CalculateProjection()
        {
            double initialAmount;
            double monthlyDeposit;
            double enteredRate;
            int duration;
            if (!TryParseNumber(initialAmountBox.Text, out initialAmount) || initialAmount < 0)
            {
                ShowInputError("Informe um valor inicial válido, igual ou maior que zero.");
                return;
            }
            if (!TryParseNumber(monthlyDepositBox.Text, out monthlyDeposit) || monthlyDeposit < 0)
            {
                ShowInputError("Informe um aporte mensal válido, igual ou maior que zero.");
                return;
            }
            if (!TryParseNumber(rateBox.Text, out enteredRate) || enteredRate <= -100 || enteredRate > 100)
            {
                ShowInputError("A taxa deve ser maior que -100% e não pode passar de 100% por período.");
                return;
            }
            if (!Int32.TryParse(durationBox.Text.Trim(), NumberStyles.Integer, Brazilian, out duration) || duration < 1)
            {
                ShowInputError("Informe um prazo inteiro maior que zero.");
                return;
            }

            if (durationUnitBox.SelectedIndex == 1 && duration > 50)
            {
                ShowInputError("O prazo máximo é de 50 anos.");
                return;
            }
            int months = durationUnitBox.SelectedIndex == 1 ? duration * 12 : duration;
            if (months > 600)
            {
                ShowInputError("O prazo máximo é de 600 meses (50 anos).");
                return;
            }

            double monthlyRate = enteredRate / 100.0;
            if (rateBasisBox.SelectedIndex == 1)
                monthlyRate = Math.Pow(1.0 + monthlyRate, 1.0 / 12.0) - 1.0;

            statusLabel.ForeColor = Color.FromArgb(133, 157, 164);
            scheduleGrid.Rows.Clear();
            double balance = initialAmount;
            for (int month = 1; month <= months; month++)
            {
                double openingBalance = balance;
                double interest = openingBalance * monthlyRate;
                balance = openingBalance + interest + monthlyDeposit;
                if (Double.IsInfinity(balance) || Double.IsNaN(balance))
                {
                    scheduleGrid.Rows.Clear();
                    ShowInputError("O resultado é grande demais para exibir. Reduza a taxa ou o prazo.");
                    return;
                }

                int rowIndex = scheduleGrid.Rows.Add(
                    month.ToString(Brazilian),
                    FormatMoney(openingBalance),
                    FormatMoney(monthlyDeposit),
                    FormatMoney(interest),
                    FormatMoney(balance));
                scheduleGrid.Rows[rowIndex].Cells[0].Style.ForeColor = Color.FromArgb(202, 168, 114);
            }

            double totalInvested = initialAmount + monthlyDeposit * months;
            double earnedInterest = balance - totalInvested;
            double returnPercent = totalInvested == 0 ? 0 : earnedInterest / totalInvested * 100.0;
            finalAmountLabel.Text = FormatMoney(balance);
            investedAmountLabel.Text = FormatMoney(totalInvested);
            interestAmountLabel.Text = FormatMoney(earnedInterest);
            returnAmountLabel.Text = "Rendimento sobre os aportes: " + returnPercent.ToString("+0.00;-0.00;0.00", Brazilian) + "%";
            ((SmoothValueLabel)finalAmountLabel).Pulse();
            ((SmoothValueLabel)investedAmountLabel).Pulse();
            ((SmoothValueLabel)interestAmountLabel).Pulse();
            ((SmoothValueLabel)returnAmountLabel).Pulse();
            statusLabel.Text = "Prazo: " + months.ToString(Brazilian) + " meses  ·  Juros compostos mensalmente  ·  Aportes no fim do mês.";
        }

        private void ClearProjection()
        {
            initialAmountBox.Text = "0";
            monthlyDepositBox.Text = "0";
            rateBox.Text = "0";
            durationBox.Text = "12";
            rateBasisBox.SelectedIndex = 0;
            durationUnitBox.SelectedIndex = 0;
            CalculateProjection();
        }

        private void ShowInputError(string message)
        {
            statusLabel.Text = message;
            statusLabel.ForeColor = Color.FromArgb(233, 132, 116);
        }

        private static bool TryParseNumber(string text, out double value)
        {
            string normalized = (text ?? "").Trim().Replace("R$", "").Replace(" ", "");
            int comma = normalized.LastIndexOf(',');
            int dot = normalized.LastIndexOf('.');
            if (comma >= 0 && dot >= 0)
            {
                if (comma > dot)
                    normalized = normalized.Replace(".", "").Replace(',', '.');
                else
                    normalized = normalized.Replace(",", "");
            }
            else if (comma >= 0)
            {
                normalized = normalized.Replace(',', '.');
            }

            return Double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
                !Double.IsNaN(value) && !Double.IsInfinity(value);
        }

        private static string FormatMoney(double value)
        {
            if (Math.Abs(value) >= 1000000000000000.0)
                return "R$ " + value.ToString("0.00E+0", Brazilian);
            return value.ToString("C2", Brazilian);
        }
    }

    internal sealed class InvestmentGoalPage : Panel
    {
        private readonly TextBox targetAmountBox;
        private readonly TextBox currentSavingsBox;
        private readonly TextBox rateBox;
        private readonly ComboBox rateBasisBox;
        private readonly TextBox durationBox;
        private readonly ComboBox durationUnitBox;
        private readonly DataGridView scheduleGrid;
        private readonly Label monthlyDepositLabel;
        private readonly Label endingBalanceLabel;
        private readonly Label interestAmountLabel;
        private readonly Label statusLabel;

        private static readonly CultureInfo Brazilian = CultureInfo.GetCultureInfo("pt-BR");

        public InvestmentGoalPage()
        {
            DoubleBuffered = true;
            BackColor = Color.FromArgb(13, 22, 30);

            Label title = new Label();
            title.SetBounds(28, 24, 640, 38);
            title.Text = "META DE INVESTIMENTO";
            title.ForeColor = Color.FromArgb(239, 204, 139);
            title.Font = new Font("Georgia", 17F, FontStyle.Bold);
            Controls.Add(title);

            Label subtitle = new Label();
            subtitle.SetBounds(30, 63, 820, 24);
            subtitle.Text = "Descubra quanto guardar por mês para alcançar o valor desejado.";
            subtitle.ForeColor = Color.FromArgb(160, 178, 179);
            subtitle.Font = new Font("Segoe UI", 9F);
            Controls.Add(subtitle);

            Panel inputCard = new RoundedPanel();
            inputCard.SetBounds(28, 104, 300, 520);
            inputCard.BackColor = Color.FromArgb(23, 38, 47);
            Controls.Add(inputCard);

            Label inputTitle = new Label();
            inputTitle.SetBounds(20, 18, 260, 24);
            inputTitle.Text = "SUA META";
            inputTitle.ForeColor = Color.FromArgb(239, 204, 139);
            inputTitle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            inputCard.Controls.Add(inputTitle);

            AddInputLabel(inputCard, "VALOR DESEJADO (R$)", 20, 58);
            targetAmountBox = CreateInput("100000");
            FinanceUi.FormatMoneyInput(targetAmountBox);
            targetAmountBox.SetBounds(20, 80, 260, 34);
            inputCard.Controls.Add(targetAmountBox);

            AddInputLabel(inputCard, "QUANTO VOCÊ JÁ TEM (R$)", 20, 128);
            currentSavingsBox = CreateInput("10000");
            FinanceUi.FormatMoneyInput(currentSavingsBox);
            currentSavingsBox.SetBounds(20, 150, 260, 34);
            inputCard.Controls.Add(currentSavingsBox);

            AddInputLabel(inputCard, "TAXA EFETIVA (%)", 20, 198);
            rateBox = CreateInput("1");
            rateBox.SetBounds(20, 220, 142, 34);
            inputCard.Controls.Add(rateBox);

            rateBasisBox = CreateCombo(new string[] { "Ao mês", "Ao ano" });
            rateBasisBox.SetBounds(170, 220, 110, 34);
            inputCard.Controls.Add(rateBasisBox);

            AddInputLabel(inputCard, "PRAZO PARA A META", 20, 268);
            durationBox = CreateInput("5");
            durationBox.SetBounds(20, 290, 142, 34);
            inputCard.Controls.Add(durationBox);

            durationUnitBox = CreateCombo(new string[] { "Meses", "Anos" });
            durationUnitBox.SetBounds(170, 290, 110, 34);
            durationUnitBox.SelectedIndex = 1;
            inputCard.Controls.Add(durationUnitBox);

            Button calculateButton = CreateButton("Calcular meta", Color.FromArgb(170, 112, 53), Color.White);
            calculateButton.SetBounds(20, 352, 155, 42);
            calculateButton.Click += delegate { CalculateGoal(); };
            inputCard.Controls.Add(calculateButton);

            Button clearButton = CreateButton("Limpar", Color.FromArgb(48, 71, 76), Color.FromArgb(239, 225, 194));
            clearButton.SetBounds(185, 352, 95, 42);
            clearButton.Click += delegate { ClearGoal(); };
            inputCard.Controls.Add(clearButton);

            Label inputHint = new Label();
            inputHint.SetBounds(20, 416, 260, 70);
            inputHint.Text = "O valor que você já tem rende desde o início. Os aportes mensais entram no fim de cada mês.";
            inputHint.ForeColor = Color.FromArgb(160, 178, 179);
            inputHint.Font = new Font("Segoe UI", 8.5F);
            inputCard.Controls.Add(inputHint);

            targetAmountBox.KeyDown += InputKeyDown;
            currentSavingsBox.KeyDown += InputKeyDown;
            rateBox.KeyDown += InputKeyDown;
            durationBox.KeyDown += InputKeyDown;

            Panel depositCard = new RoundedPanel();
            depositCard.SetBounds(350, 104, 538, 150);
            depositCard.BackColor = Color.FromArgb(39, 57, 63);
            Controls.Add(depositCard);

            Label depositCaption = new Label();
            depositCaption.SetBounds(22, 18, 440, 22);
            depositCaption.Text = "APORTE MENSAL NECESSÁRIO";
            depositCaption.ForeColor = Color.FromArgb(239, 204, 139);
            depositCaption.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            depositCard.Controls.Add(depositCaption);

            monthlyDepositLabel = new SmoothValueLabel();
            monthlyDepositLabel.SetBounds(20, 46, 490, 58);
            monthlyDepositLabel.Text = "R$ 0,00";
            monthlyDepositLabel.ForeColor = Color.White;
            monthlyDepositLabel.Font = new Font("Georgia", 25F, FontStyle.Bold);
            depositCard.Controls.Add(monthlyDepositLabel);

            Label depositNote = new Label();
            depositNote.SetBounds(22, 112, 490, 20);
            depositNote.Text = "Valor estimado para chegar à meta no prazo escolhido";
            depositNote.ForeColor = Color.FromArgb(180, 201, 194);
            depositNote.Font = new Font("Segoe UI", 8.5F);
            depositCard.Controls.Add(depositNote);

            Panel endingCard = CreateMetricCard(350, 270, "SALDO ESTIMADO NO PRAZO", out endingBalanceLabel);
            Controls.Add(endingCard);
            Panel interestCard = CreateMetricCard(628, 270, "JUROS ESTIMADOS", out interestAmountLabel);
            Controls.Add(interestCard);

            Label scheduleTitle = new Label();
            scheduleTitle.SetBounds(350, 390, 400, 22);
            scheduleTitle.Text = "PLANO MÊS A MÊS";
            scheduleTitle.ForeColor = Color.FromArgb(239, 204, 139);
            scheduleTitle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            Controls.Add(scheduleTitle);

            scheduleGrid = new DataGridView();
            scheduleGrid.SetBounds(350, 416, 538, 230);
            scheduleGrid.ReadOnly = true;
            scheduleGrid.AllowUserToAddRows = false;
            scheduleGrid.AllowUserToDeleteRows = false;
            scheduleGrid.AllowUserToResizeRows = false;
            scheduleGrid.RowHeadersVisible = false;
            scheduleGrid.MultiSelect = false;
            scheduleGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            scheduleGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            scheduleGrid.BackgroundColor = Color.FromArgb(23, 38, 47);
            scheduleGrid.BorderStyle = BorderStyle.None;
            scheduleGrid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            scheduleGrid.GridColor = Color.FromArgb(47, 65, 70);
            scheduleGrid.EnableHeadersVisualStyles = false;
            scheduleGrid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            scheduleGrid.ColumnHeadersHeight = 38;
            scheduleGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(39, 57, 63);
            scheduleGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(239, 204, 139);
            scheduleGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            scheduleGrid.DefaultCellStyle.BackColor = Color.FromArgb(23, 38, 47);
            scheduleGrid.DefaultCellStyle.ForeColor = Color.FromArgb(235, 231, 216);
            scheduleGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(48, 71, 76);
            scheduleGrid.DefaultCellStyle.SelectionForeColor = Color.White;
            scheduleGrid.DefaultCellStyle.Font = new Font("Segoe UI", 8.5F);
            scheduleGrid.DefaultCellStyle.Padding = new Padding(3, 0, 1, 0);
            scheduleGrid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(26, 43, 52);
            scheduleGrid.RowTemplate.Height = 30;
            scheduleGrid.Columns.Add("month", "MÊS");
            scheduleGrid.Columns.Add("opening", "SALDO INICIAL");
            scheduleGrid.Columns.Add("deposit", "APORTE");
            scheduleGrid.Columns.Add("interest", "JUROS");
            scheduleGrid.Columns.Add("closing", "SALDO FINAL");
            scheduleGrid.Columns[0].FillWeight = 45;
            scheduleGrid.Columns[1].FillWeight = 105;
            scheduleGrid.Columns[2].FillWeight = 85;
            scheduleGrid.Columns[3].FillWeight = 85;
            scheduleGrid.Columns[4].FillWeight = 110;
            Controls.Add(scheduleGrid);

            statusLabel = new Label();
            statusLabel.SetBounds(350, 654, 538, 24);
            statusLabel.Text = "Estimativa mensal; resultados reais podem variar.";
            statusLabel.ForeColor = Color.FromArgb(133, 157, 164);
            statusLabel.Font = new Font("Segoe UI", 8.5F);
            Controls.Add(statusLabel);

            CalculateGoal();
        }

        private static void AddInputLabel(Control parent, string text, int x, int y)
        {
            Label label = new Label();
            label.SetBounds(x, y, 260, 20);
            label.Text = text;
            label.ForeColor = Color.FromArgb(239, 204, 139);
            label.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            parent.Controls.Add(label);
        }

        private static TextBox CreateInput(string value)
        {
            TextBox box = new RoundedTextBox();
            box.Text = value;
            box.Font = new Font("Segoe UI", 10F);
            box.TextAlign = HorizontalAlignment.Right;
            box.BackColor = Color.FromArgb(13, 22, 30);
            box.ForeColor = Color.FromArgb(235, 231, 216);
            box.BorderStyle = BorderStyle.FixedSingle;
            return box;
        }

        private static ComboBox CreateCombo(string[] items)
        {
            ComboBox combo = new RoundedComboBox();
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.FlatStyle = FlatStyle.Flat;
            combo.Font = new Font("Segoe UI", 9F);
            combo.BackColor = Color.FromArgb(13, 22, 30);
            combo.ForeColor = Color.FromArgb(235, 231, 216);
            combo.Items.AddRange(items);
            combo.SelectedIndex = 0;
            return combo;
        }

        private static Button CreateButton(string text, Color backColor, Color foreColor)
        {
            RoundButton button = new RoundButton();
            button.CornerRadius = 12;
            button.Text = text;
            button.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            button.BackColor = backColor;
            button.ForeColor = foreColor;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.Cursor = Cursors.Hand;
            return button;
        }

        private static Panel CreateMetricCard(int x, int y, string caption, out Label valueLabel)
        {
            Panel card = new RoundedPanel();
            card.SetBounds(x, y, 260, 105);
            card.BackColor = Color.FromArgb(23, 38, 47);
            Label label = new Label();
            label.SetBounds(16, 14, 230, 20);
            label.Text = caption;
            label.ForeColor = Color.FromArgb(160, 178, 179);
            label.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            card.Controls.Add(label);

            valueLabel = new SmoothValueLabel();
            valueLabel.SetBounds(15, 39, 232, 48);
            valueLabel.Text = "R$ 0,00";
            valueLabel.ForeColor = Color.White;
            valueLabel.Font = new Font("Georgia", 17F, FontStyle.Bold);
            card.Controls.Add(valueLabel);
            return card;
        }

        private void InputKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                CalculateGoal();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void CalculateGoal()
        {
            double targetAmount;
            double currentSavings;
            double enteredRate;
            int duration;
            if (!TryParseNumber(targetAmountBox.Text, out targetAmount) || targetAmount <= 0)
            {
                ShowInputError("Informe uma meta válida, maior que zero.");
                return;
            }
            if (!TryParseNumber(currentSavingsBox.Text, out currentSavings) || currentSavings < 0)
            {
                ShowInputError("Informe um saldo atual válido, igual ou maior que zero.");
                return;
            }
            if (!TryParseNumber(rateBox.Text, out enteredRate) || enteredRate <= -100 || enteredRate > 100)
            {
                ShowInputError("A taxa deve ser maior que -100% e não pode passar de 100% por período.");
                return;
            }
            if (!Int32.TryParse(durationBox.Text.Trim(), NumberStyles.Integer, Brazilian, out duration) || duration < 1)
            {
                ShowInputError("Informe um prazo inteiro maior que zero.");
                return;
            }
            if (durationUnitBox.SelectedIndex == 1 && duration > 50)
            {
                ShowInputError("O prazo máximo é de 50 anos.");
                return;
            }

            int months = durationUnitBox.SelectedIndex == 1 ? duration * 12 : duration;
            if (months > 600)
            {
                ShowInputError("O prazo máximo é de 600 meses (50 anos).");
                return;
            }

            double monthlyRate = enteredRate / 100.0;
            if (rateBasisBox.SelectedIndex == 1)
                monthlyRate = Math.Pow(1.0 + monthlyRate, 1.0 / 12.0) - 1.0;
            double growthFactor = Math.Pow(1.0 + monthlyRate, months);
            double valueOfCurrentSavings = currentSavings * growthFactor;
            double annuityFactor = Math.Abs(monthlyRate) < 0.000000000001
                ? months
                : (growthFactor - 1.0) / monthlyRate;
            double monthlyDeposit = Math.Max(0, (targetAmount - valueOfCurrentSavings) / annuityFactor);

            statusLabel.ForeColor = Color.FromArgb(133, 157, 164);
            scheduleGrid.Rows.Clear();
            double balance = currentSavings;
            for (int month = 1; month <= months; month++)
            {
                double openingBalance = balance;
                double interest = openingBalance * monthlyRate;
                balance = openingBalance + interest + monthlyDeposit;
                if (Double.IsInfinity(balance) || Double.IsNaN(balance))
                {
                    scheduleGrid.Rows.Clear();
                    ShowInputError("O resultado é grande demais para exibir. Reduza a taxa ou o prazo.");
                    return;
                }

                int rowIndex = scheduleGrid.Rows.Add(
                    month.ToString(Brazilian),
                    FormatMoney(openingBalance),
                    FormatMoney(monthlyDeposit),
                    FormatMoney(interest),
                    FormatMoney(balance));
                scheduleGrid.Rows[rowIndex].Cells[0].Style.ForeColor = Color.FromArgb(202, 168, 114);
            }

            double totalInvested = currentSavings + monthlyDeposit * months;
            double earnedInterest = balance - totalInvested;
            monthlyDepositLabel.Text = FormatMoney(monthlyDeposit);
            endingBalanceLabel.Text = FormatMoney(balance);
            interestAmountLabel.Text = FormatMoney(earnedInterest);
            ((SmoothValueLabel)monthlyDepositLabel).Pulse();
            ((SmoothValueLabel)endingBalanceLabel).Pulse();
            ((SmoothValueLabel)interestAmountLabel).Pulse();
            if (monthlyDeposit == 0)
                statusLabel.Text = "Seu saldo atual já deve alcançar ou superar a meta no prazo escolhido.";
            else
                statusLabel.Text = "Total aportado: " + FormatMoney(totalInvested) + "  ·  Aportes no fim de cada mês.";
        }

        private void ClearGoal()
        {
            targetAmountBox.Text = "100000";
            currentSavingsBox.Text = "0";
            rateBox.Text = "0";
            durationBox.Text = "12";
            rateBasisBox.SelectedIndex = 0;
            durationUnitBox.SelectedIndex = 0;
            CalculateGoal();
        }

        private void ShowInputError(string message)
        {
            statusLabel.Text = message;
            statusLabel.ForeColor = Color.FromArgb(233, 132, 116);
        }

        private static bool TryParseNumber(string text, out double value)
        {
            string normalized = (text ?? "").Trim().Replace("R$", "").Replace(" ", "");
            int comma = normalized.LastIndexOf(',');
            int dot = normalized.LastIndexOf('.');
            if (comma >= 0 && dot >= 0)
            {
                if (comma > dot)
                    normalized = normalized.Replace(".", "").Replace(',', '.');
                else
                    normalized = normalized.Replace(",", "");
            }
            else if (comma >= 0)
            {
                normalized = normalized.Replace(',', '.');
            }

            return Double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
                !Double.IsNaN(value) && !Double.IsInfinity(value);
        }

        private static string FormatMoney(double value)
        {
            if (Math.Abs(value) >= 1000000000000000.0)
                return "R$ " + value.ToString("0.00E+0", Brazilian);
            return value.ToString("C2", Brazilian);
        }
    }

    internal class SmoothButton : Button
    {
        private readonly System.Windows.Forms.Timer hoverTimer;
        private Color normalColor;
        private Color startColor;
        private Color targetColor;
        private bool hovered;
        private bool pressed;
        private bool changingColor;
        private int frame;

        public SmoothButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            normalColor = BackColor;
            hoverTimer = new System.Windows.Forms.Timer();
            hoverTimer.Interval = 15;
            hoverTimer.Tick += AnimateHover;
        }

        protected override void OnBackColorChanged(EventArgs e)
        {
            base.OnBackColorChanged(e);
            if (!changingColor)
            {
                normalColor = BackColor;
                if (hovered && hoverTimer != null) AnimateTo(pressed ? ControlPaint.Dark(normalColor, 0.1F) : HoverColor());
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            FlatAppearance.MouseOverBackColor = BackColor;
            FlatAppearance.MouseDownBackColor = ControlPaint.Dark(BackColor, 0.08F);
            base.OnMouseEnter(e);
            hovered = true;
            AnimateTo(HoverColor());
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hovered = false;
            pressed = false;
            AnimateTo(normalColor);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            FlatAppearance.MouseDownBackColor = BackColor;
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                pressed = true;
                AnimateTo(ControlPaint.Dark(normalColor, 0.1F));
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            pressed = false;
            AnimateTo(hovered ? HoverColor() : normalColor);
        }

        private Color HoverColor()
        {
            return ControlPaint.Light(normalColor, 0.12F);
        }

        private void AnimateTo(Color color)
        {
            if (hoverTimer == null || IsDisposed) return;
            startColor = BackColor;
            targetColor = color;
            frame = 0;
            hoverTimer.Stop();
            if (startColor.ToArgb() == targetColor.ToArgb()) return;
            hoverTimer.Start();
        }

        private void AnimateHover(object sender, EventArgs e)
        {
            frame++;
            double progress = Math.Min(1.0, frame / 8.0);
            double eased = 1.0 - Math.Pow(1.0 - progress, 2.0);
            Color color = Blend(startColor, targetColor, eased);
            changingColor = true;
            BackColor = color;
            FlatAppearance.MouseOverBackColor = color;
            FlatAppearance.MouseDownBackColor = ControlPaint.Dark(color, 0.08F);
            changingColor = false;
            Invalidate();
            if (progress >= 1.0)
            {
                hoverTimer.Stop();
                changingColor = true;
                BackColor = targetColor;
                FlatAppearance.MouseOverBackColor = targetColor;
                FlatAppearance.MouseDownBackColor = ControlPaint.Dark(targetColor, 0.08F);
                changingColor = false;
            }
        }

        private static Color Blend(Color from, Color to, double amount)
        {
            int red = (int)Math.Round(from.R + (to.R - from.R) * amount);
            int green = (int)Math.Round(from.G + (to.G - from.G) * amount);
            int blue = (int)Math.Round(from.B + (to.B - from.B) * amount);
            return Color.FromArgb(255, red, green, blue);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && hoverTimer != null) hoverTimer.Dispose();
            base.Dispose(disposing);
        }
    }

    internal sealed class SmoothValueLabel : Label
    {
        private readonly System.Windows.Forms.Timer pulseTimer;
        private Color restColor;
        private int frame;
        private bool pulsing;

        public SmoothValueLabel()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
            pulseTimer = new System.Windows.Forms.Timer();
            pulseTimer.Interval = 15;
            pulseTimer.Tick += AnimatePulse;
        }

        public void Pulse()
        {
            if (!pulsing) restColor = ForeColor;
            pulsing = true;
            frame = 0;
            pulseTimer.Stop();
            SetPulseColor(Color.FromArgb(239, 204, 139));
            pulseTimer.Start();
        }

        private void AnimatePulse(object sender, EventArgs e)
        {
            frame++;
            double progress = Math.Min(1.0, frame / 10.0);
            double eased = 1.0 - Math.Pow(1.0 - progress, 2.0);
            Color accent = Color.FromArgb(239, 204, 139);
            SetPulseColor(Blend(accent, restColor, eased));
            if (progress >= 1.0)
            {
                pulseTimer.Stop();
                pulsing = false;
                SetPulseColor(restColor);
            }
        }

        private void SetPulseColor(Color color)
        {
            ForeColor = color;
            Invalidate();
        }

        private static Color Blend(Color from, Color to, double amount)
        {
            int red = (int)Math.Round(from.R + (to.R - from.R) * amount);
            int green = (int)Math.Round(from.G + (to.G - from.G) * amount);
            int blue = (int)Math.Round(from.B + (to.B - from.B) * amount);
            return Color.FromArgb(red, green, blue);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && pulseTimer != null) pulseTimer.Dispose();
            base.Dispose(disposing);
        }
    }

    internal sealed class BufferedPanel : Panel
    {
        public BufferedPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            DoubleBuffered = true;
        }
    }

    internal sealed class RoundedPanel : Panel
    {
        public RoundedPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            DoubleBuffered = true;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Width > 0 && Height > 0)
                Region = new Region(MainForm.RoundedRectangle(new Rectangle(0, 0, Width, Height), Math.Min(16, Math.Min(Width, Height) / 2)));
        }
    }

    internal sealed class RoundedTextBox : TextBox
    {
        public RoundedTextBox()
        {
            BorderStyle = BorderStyle.FixedSingle;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Width > 0 && Height > 0)
                Region = new Region(MainForm.RoundedRectangle(new Rectangle(0, 0, Width, Height), Math.Min(8, Height / 2)));
        }
    }

    internal sealed class RoundedComboBox : ComboBox
    {
        public RoundedComboBox()
        {
            FlatStyle = FlatStyle.Flat;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Width > 0 && Height > 0)
                Region = new Region(MainForm.RoundedRectangle(new Rectangle(0, 0, Width, Height), Math.Min(8, Height / 2)));
        }
    }

    internal static class FinanceUi
    {
        internal static readonly CultureInfo Brazilian = new CultureInfo("pt-BR");
        internal static readonly Color Background = Color.FromArgb(13, 22, 30);
        internal static readonly Color Card = Color.FromArgb(23, 38, 47);
        internal static readonly Color Raised = Color.FromArgb(39, 57, 63);
        internal static readonly Color Gold = Color.FromArgb(239, 204, 139);
        internal static readonly Color Text = Color.FromArgb(235, 231, 216);
        internal static readonly Color Muted = Color.FromArgb(160, 178, 179);

        internal static void FormatMoneyInput(TextBox box)
        {
            if (box == null) return;
            FormatMoneyInputValue(box);
            box.Leave += delegate { FormatMoneyInputValue(box); };
        }

        private static void FormatMoneyInputValue(TextBox box)
        {
            double value;
            if (TryParseNumber(box.Text, out value))
                box.Text = value.ToString("N2", Brazilian);
        }

        internal static void AddLabel(Control parent, string text, int x, int y, int width, int height, bool gold, float size, bool bold)
        {
            Label label = new Label();
            label.SetBounds(x, y, width, height);
            label.Text = text;
            label.ForeColor = gold ? Gold : Muted;
            label.Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular);
            parent.Controls.Add(label);
        }

        internal static TextBox CreateInput(string value)
        {
            TextBox box = new RoundedTextBox();
            box.Text = value;
            box.Font = new Font("Segoe UI", 10F);
            box.TextAlign = HorizontalAlignment.Right;
            box.BackColor = Background;
            box.ForeColor = Text;
            box.BorderStyle = BorderStyle.FixedSingle;
            return box;
        }

        internal static ComboBox CreateCombo(string[] items)
        {
            ComboBox combo = new RoundedComboBox();
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.FlatStyle = FlatStyle.Flat;
            combo.Font = new Font("Segoe UI", 9F);
            combo.BackColor = Background;
            combo.ForeColor = Text;
            combo.Items.AddRange(items);
            if (combo.Items.Count > 0) combo.SelectedIndex = 0;
            return combo;
        }

        internal static Button CreateButton(string text, Color backColor)
        {
            RoundButton button = new RoundButton();
            button.CornerRadius = 12;
            button.Text = text;
            button.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            button.BackColor = backColor;
            button.ForeColor = Color.White;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.Cursor = Cursors.Hand;
            return button;
        }

        internal static DataGridView CreateGrid(string[] headings)
        {
            DataGridView grid = new DataGridView();
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.RowHeadersVisible = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.BackgroundColor = Card;
            grid.BorderStyle = BorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.GridColor = Color.FromArgb(47, 65, 70);
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.ColumnHeadersHeight = 36;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Raised;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Gold;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            grid.DefaultCellStyle.BackColor = Card;
            grid.DefaultCellStyle.ForeColor = Text;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(48, 71, 76);
            grid.DefaultCellStyle.SelectionForeColor = Color.White;
            grid.DefaultCellStyle.Font = new Font("Segoe UI", 8.5F);
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(26, 43, 52);
            grid.RowTemplate.Height = 29;
            foreach (string heading in headings) grid.Columns.Add(heading, heading);
            return grid;
        }

        internal static Panel CreateMetricCard(int x, int y, int width, int height, string caption, out Label valueLabel)
        {
            Panel card = new RoundedPanel();
            card.SetBounds(x, y, width, height);
            card.BackColor = Card;
            Label captionLabel = new Label();
            captionLabel.SetBounds(16, 12, width - 32, 20);
            captionLabel.Text = caption;
            captionLabel.ForeColor = Muted;
            captionLabel.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            card.Controls.Add(captionLabel);
            valueLabel = new SmoothValueLabel();
            valueLabel.SetBounds(15, 37, width - 30, height - 45);
            valueLabel.Text = "R$ 0,00";
            valueLabel.ForeColor = Color.White;
            valueLabel.Font = new Font("Georgia", 16F, FontStyle.Bold);
            card.Controls.Add(valueLabel);
            return card;
        }

        internal static bool TryParseNumber(string text, out double value)
        {
            string normalized = (text ?? "").Trim().Replace("R$", "").Replace(" ", "");
            int comma = normalized.LastIndexOf(',');
            int dot = normalized.LastIndexOf('.');
            if (comma >= 0 && dot >= 0)
            {
                if (comma > dot) normalized = normalized.Replace(".", "").Replace(',', '.');
                else normalized = normalized.Replace(",", "");
            }
            else if (comma >= 0) normalized = normalized.Replace(',', '.');
            return Double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
                !Double.IsNaN(value) && !Double.IsInfinity(value);
        }

        internal static string FormatMoney(double value)
        {
            if (Math.Abs(value) >= 1000000000000000.0)
                return "R$ " + value.ToString("0.00E+0", Brazilian);
            return value.ToString("C2", Brazilian);
        }
    }

    internal sealed class LoanCalculatorPage : Panel
    {
        private readonly TextBox principalBox;
        private readonly TextBox rateBox;
        private readonly TextBox termBox;
        private readonly ComboBox methodBox;
        private readonly Label installmentLabel;
        private readonly Label interestLabel;
        private readonly Label totalPaidLabel;
        private readonly Label statusLabel;
        private readonly DataGridView scheduleGrid;

        public LoanCalculatorPage()
        {
            DoubleBuffered = true;
            BackColor = FinanceUi.Background;
            Label title = new Label();
            title.SetBounds(28, 24, 760, 38);
            title.Text = "EMPRÉSTIMOS E FINANCIAMENTOS";
            title.ForeColor = FinanceUi.Gold;
            title.Font = new Font("Georgia", 17F, FontStyle.Bold);
            Controls.Add(title);
            FinanceUi.AddLabel(this, "Compare parcelas e acompanhe como a dívida diminui a cada mês.", 30, 63, 820, 24, false, 9F, false);

            Panel inputCard = new RoundedPanel();
            inputCard.SetBounds(28, 104, 300, 530);
            inputCard.BackColor = FinanceUi.Card;
            Controls.Add(inputCard);
            FinanceUi.AddLabel(inputCard, "DADOS DO FINANCIAMENTO", 20, 18, 260, 22, true, 9F, true);
            FinanceUi.AddLabel(inputCard, "VALOR FINANCIADO (R$)", 20, 54, 260, 20, true, 8F, true);
            principalBox = FinanceUi.CreateInput("100000");
            FinanceUi.FormatMoneyInput(principalBox);
            principalBox.SetBounds(20, 76, 260, 34);
            inputCard.Controls.Add(principalBox);
            FinanceUi.AddLabel(inputCard, "JUROS AO MÊS (%)", 20, 122, 260, 20, true, 8F, true);
            rateBox = FinanceUi.CreateInput("1,5");
            rateBox.SetBounds(20, 144, 260, 34);
            inputCard.Controls.Add(rateBox);
            FinanceUi.AddLabel(inputCard, "PRAZO EM MESES", 20, 190, 260, 20, true, 8F, true);
            termBox = FinanceUi.CreateInput("36");
            termBox.SetBounds(20, 212, 260, 34);
            inputCard.Controls.Add(termBox);
            FinanceUi.AddLabel(inputCard, "SISTEMA DE AMORTIZAÇÃO", 20, 258, 260, 20, true, 8F, true);
            methodBox = FinanceUi.CreateCombo(new string[] { "Price · parcelas fixas", "SAC · amortização fixa" });
            methodBox.SetBounds(20, 280, 260, 34);
            inputCard.Controls.Add(methodBox);

            Button calculateButton = FinanceUi.CreateButton("Calcular parcelas", Color.FromArgb(170, 112, 53));
            calculateButton.SetBounds(20, 340, 160, 42);
            calculateButton.Click += delegate { CalculateLoan(); };
            inputCard.Controls.Add(calculateButton);
            Button clearButton = FinanceUi.CreateButton("Limpar", Color.FromArgb(48, 71, 76));
            clearButton.SetBounds(190, 340, 90, 42);
            clearButton.Click += delegate { ClearInputs(); };
            inputCard.Controls.Add(clearButton);
            FinanceUi.AddLabel(inputCard, "A simulação considera juros compostos mensais. Tarifas, seguros, impostos e regras específicas do banco podem alterar o custo real.", 20, 408, 260, 90, false, 8.5F, false);
            principalBox.KeyDown += InputKeyDown;
            rateBox.KeyDown += InputKeyDown;
            termBox.KeyDown += InputKeyDown;

            Panel installmentCard = new RoundedPanel();
            installmentCard.SetBounds(350, 104, 538, 126);
            installmentCard.BackColor = FinanceUi.Raised;
            Controls.Add(installmentCard);
            FinanceUi.AddLabel(installmentCard, "VALOR DA PRIMEIRA PARCELA", 22, 17, 470, 22, true, 9F, true);
            installmentLabel = new SmoothValueLabel();
            installmentLabel.SetBounds(20, 43, 490, 56);
            installmentLabel.Text = "R$ 0,00";
            installmentLabel.ForeColor = Color.White;
            installmentLabel.Font = new Font("Georgia", 25F, FontStyle.Bold);
            installmentCard.Controls.Add(installmentLabel);
            FinanceUi.AddLabel(installmentCard, "Price mantém parcelas próximas; SAC reduz o valor ao longo do tempo.", 22, 101, 490, 20, false, 8F, false);

            Panel interestCard = FinanceUi.CreateMetricCard(350, 246, 260, 100, "JUROS TOTAIS", out interestLabel);
            Controls.Add(interestCard);
            Panel paidCard = FinanceUi.CreateMetricCard(628, 246, 260, 100, "TOTAL PAGO", out totalPaidLabel);
            Controls.Add(paidCard);
            FinanceUi.AddLabel(this, "EVOLUÇÃO DA DÍVIDA", 350, 367, 400, 22, true, 9F, true);
            scheduleGrid = FinanceUi.CreateGrid(new string[] { "MÊS", "PARCELA", "JUROS", "AMORTIZAÇÃO", "SALDO" });
            scheduleGrid.SetBounds(350, 393, 538, 240);
            scheduleGrid.Columns[0].FillWeight = 38;
            scheduleGrid.Columns[1].FillWeight = 85;
            scheduleGrid.Columns[2].FillWeight = 80;
            scheduleGrid.Columns[3].FillWeight = 108;
            scheduleGrid.Columns[4].FillWeight = 90;
            Controls.Add(scheduleGrid);
            statusLabel = new Label();
            statusLabel.SetBounds(350, 644, 538, 26);
            statusLabel.Text = "Estimativa sem tarifas e custos adicionais do credor.";
            statusLabel.ForeColor = Color.FromArgb(133, 157, 164);
            statusLabel.Font = new Font("Segoe UI", 8.5F);
            Controls.Add(statusLabel);
            CalculateLoan();
        }

        private void InputKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                CalculateLoan();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void CalculateLoan()
        {
            double principal;
            double monthlyRatePercent;
            int months;
            if (!FinanceUi.TryParseNumber(principalBox.Text, out principal) || principal <= 0 || principal > 1000000000000.0)
            {
                ShowError("Informe um valor financiado válido, maior que zero.");
                return;
            }
            if (!FinanceUi.TryParseNumber(rateBox.Text, out monthlyRatePercent) || monthlyRatePercent < 0 || monthlyRatePercent > 100)
            {
                ShowError("A taxa mensal deve ficar entre 0% e 100%.");
                return;
            }
            if (!Int32.TryParse(termBox.Text.Trim(), NumberStyles.Integer, FinanceUi.Brazilian, out months) || months < 1 || months > 600)
            {
                ShowError("Informe um prazo de 1 a 600 meses.");
                return;
            }

            double rate = monthlyRatePercent / 100.0;
            double fixedInstallment = rate == 0 ? principal / months : principal * rate / (1.0 - Math.Pow(1.0 + rate, -months));
            if (Double.IsNaN(fixedInstallment) || Double.IsInfinity(fixedInstallment))
            {
                ShowError("Não foi possível calcular. Confira o valor, a taxa e o prazo.");
                return;
            }

            scheduleGrid.Rows.Clear();
            double balance = principal;
            double totalInterest = 0;
            double totalPaid = 0;
            double constantAmortization = principal / months;
            double firstInstallment = 0;
            for (int month = 1; month <= months; month++)
            {
                double opening = balance;
                double interest = opening * rate;
                double amortization = methodBox.SelectedIndex == 1 ? constantAmortization : fixedInstallment - interest;
                double installment = methodBox.SelectedIndex == 1 ? amortization + interest : fixedInstallment;
                if (month == months)
                {
                    amortization = opening;
                    installment = opening + interest;
                }
                balance = Math.Max(0, opening - amortization);
                totalInterest += interest;
                totalPaid += installment;
                if (month == 1) firstInstallment = installment;
                int row = scheduleGrid.Rows.Add(
                    month.ToString(FinanceUi.Brazilian),
                    FinanceUi.FormatMoney(installment),
                    FinanceUi.FormatMoney(interest),
                    FinanceUi.FormatMoney(amortization),
                    FinanceUi.FormatMoney(balance));
                scheduleGrid.Rows[row].Cells[0].Style.ForeColor = FinanceUi.Gold;
            }

            installmentLabel.Text = FinanceUi.FormatMoney(firstInstallment);
            interestLabel.Text = FinanceUi.FormatMoney(totalInterest);
            totalPaidLabel.Text = FinanceUi.FormatMoney(totalPaid);
            ((SmoothValueLabel)installmentLabel).Pulse();
            ((SmoothValueLabel)interestLabel).Pulse();
            ((SmoothValueLabel)totalPaidLabel).Pulse();
            statusLabel.ForeColor = Color.FromArgb(133, 157, 164);
            statusLabel.Text = (methodBox.SelectedIndex == 1 ? "SAC: parcelas decrescentes." : "Price: parcelas fixas, com ajuste de centavos na última.") +
                "  Total de " + months.ToString(FinanceUi.Brazilian) + " parcelas.";
        }

        private void ClearInputs()
        {
            principalBox.Text = "100000";
            rateBox.Text = "0";
            termBox.Text = "36";
            methodBox.SelectedIndex = 0;
            CalculateLoan();
        }

        private void ShowError(string message)
        {
            statusLabel.Text = message;
            statusLabel.ForeColor = Color.FromArgb(233, 132, 116);
        }
    }

    internal sealed class CurrencyConverterPage : Panel
    {
        private readonly TextBox amountBox;
        private readonly ComboBox fromBox;
        private readonly ComboBox toBox;
        private readonly Button refreshButton;
        private readonly Label convertedLabel;
        private readonly Label rateLabel;
        private readonly Label statusLabel;
        private readonly BackgroundWorker worker;
        private readonly Dictionary<string, CurrencyQuoteResult> quoteCache = new Dictionary<string, CurrencyQuoteResult>(StringComparer.OrdinalIgnoreCase);
        private CurrencyQuoteResult currentQuote;
        private string workingKey;
        private bool refreshPending;
        private bool swapping;

        public CurrencyConverterPage()
        {
            DoubleBuffered = true;
            BackColor = FinanceUi.Background;
            Label title = new Label();
            title.SetBounds(28, 24, 620, 38);
            title.Text = "CONVERSOR DE MOEDAS";
            title.ForeColor = FinanceUi.Gold;
            title.Font = new Font("Georgia", 17F, FontStyle.Bold);
            Controls.Add(title);
            FinanceUi.AddLabel(this, "Converta reais, dólares e euros usando taxas de referência e veja quando a consulta foi feita.", 30, 63, 840, 24, false, 9F, false);

            Panel inputCard = new RoundedPanel();
            inputCard.SetBounds(28, 108, 860, 94);
            inputCard.BackColor = FinanceUi.Card;
            Controls.Add(inputCard);
            FinanceUi.AddLabel(inputCard, "VALOR", 18, 12, 210, 18, true, 8F, true);
            amountBox = FinanceUi.CreateInput("100");
            FinanceUi.FormatMoneyInput(amountBox);
            amountBox.SetBounds(18, 34, 200, 38);
            inputCard.Controls.Add(amountBox);
            FinanceUi.AddLabel(inputCard, "DE", 238, 12, 140, 18, true, 8F, true);
            fromBox = CreateCurrencyCombo();
            fromBox.SetBounds(238, 34, 180, 38);
            fromBox.SelectedIndex = 0;
            inputCard.Controls.Add(fromBox);
            Button swapButton = FinanceUi.CreateButton("⇄", Color.FromArgb(48, 71, 76));
            swapButton.SetBounds(430, 34, 54, 38);
            swapButton.Font = new Font("Segoe UI Symbol", 15F, FontStyle.Bold);
            swapButton.Click += delegate
            {
                swapping = true;
                int oldFrom = fromBox.SelectedIndex;
                fromBox.SelectedIndex = toBox.SelectedIndex;
                toBox.SelectedIndex = oldFrom;
                swapping = false;
                RequestQuote(false);
            };
            inputCard.Controls.Add(swapButton);
            FinanceUi.AddLabel(inputCard, "PARA", 500, 12, 140, 18, true, 8F, true);
            toBox = CreateCurrencyCombo();
            toBox.SetBounds(500, 34, 180, 38);
            toBox.SelectedIndex = 1;
            inputCard.Controls.Add(toBox);
            refreshButton = FinanceUi.CreateButton("Atualizar cotação", Color.FromArgb(170, 112, 53));
            refreshButton.SetBounds(696, 34, 146, 38);
            refreshButton.Click += delegate { RequestQuote(true); };
            inputCard.Controls.Add(refreshButton);

            Panel resultCard = new RoundedPanel();
            resultCard.SetBounds(28, 222, 860, 170);
            resultCard.BackColor = FinanceUi.Raised;
            Controls.Add(resultCard);
            FinanceUi.AddLabel(resultCard, "VALOR CONVERTIDO", 24, 18, 500, 22, true, 9F, true);
            convertedLabel = new SmoothValueLabel();
            convertedLabel.SetBounds(22, 48, 810, 64);
            convertedLabel.Text = "—";
            convertedLabel.ForeColor = Color.White;
            convertedLabel.Font = new Font("Georgia", 27F, FontStyle.Bold);
            resultCard.Controls.Add(convertedLabel);
            rateLabel = new Label();
            rateLabel.SetBounds(24, 124, 810, 22);
            rateLabel.Text = "Escolha as moedas para consultar a taxa.";
            rateLabel.ForeColor = Color.FromArgb(180, 201, 194);
            rateLabel.Font = new Font("Segoe UI", 9F);
            resultCard.Controls.Add(rateLabel);

            statusLabel = new Label();
            statusLabel.SetBounds(30, 408, 850, 42);
            statusLabel.Text = "A cotação aparece após a consulta. A taxa pode mudar conforme as fontes publicam novos valores.";
            statusLabel.ForeColor = Color.FromArgb(133, 157, 164);
            statusLabel.Font = new Font("Segoe UI", 9F);
            Controls.Add(statusLabel);
            LinkLabel attribution = new LinkLabel();
            attribution.SetBounds(30, 464, 850, 48);
            attribution.Text = "Fonte: Frankfurter · taxas de referência de bancos centrais; não representa preço de compra e venda de uma corretora. Abrir informações da fonte.";
            attribution.LinkColor = Color.FromArgb(210, 178, 122);
            attribution.ActiveLinkColor = FinanceUi.Gold;
            attribution.VisitedLinkColor = Color.FromArgb(210, 178, 122);
            attribution.Font = new Font("Segoe UI", 8.5F);
            attribution.LinkArea = new LinkArea(attribution.Text.Length - 26, 26);
            attribution.LinkClicked += delegate { try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://frankfurter.dev/") { UseShellExecute = true }); } catch { } };
            Controls.Add(attribution);

            worker = new BackgroundWorker();
            worker.DoWork += delegate(object sender, DoWorkEventArgs e)
            {
                CurrencyQuoteInput input = e.Argument as CurrencyQuoteInput;
                if (input == null) throw new InvalidOperationException("Consulta de moeda inválida.");
                e.Result = DownloadQuote(input.From, input.To);
            };
            worker.RunWorkerCompleted += QuoteWorkerCompleted;
            amountBox.TextChanged += delegate { UpdateConversion(); };
            fromBox.SelectedIndexChanged += delegate { if (!swapping) RequestQuote(false); };
            toBox.SelectedIndexChanged += delegate { if (!swapping) RequestQuote(false); };
        }

        public void EnsureQuote()
        {
            RequestQuote(false);
        }

        private static ComboBox CreateCurrencyCombo()
        {
            return FinanceUi.CreateCombo(new string[] { "BRL · Real brasileiro", "USD · Dólar americano", "EUR · Euro" });
        }

        private string SelectedFrom { get { return CurrencyCode(fromBox.SelectedIndex); } }
        private string SelectedTo { get { return CurrencyCode(toBox.SelectedIndex); } }

        private static string CurrencyCode(int index)
        {
            return index == 1 ? "USD" : index == 2 ? "EUR" : "BRL";
        }

        private static string PairKey(string from, string to)
        {
            return from + "/" + to;
        }

        private void RequestQuote(bool force)
        {
            string from = SelectedFrom;
            string to = SelectedTo;
            if (String.IsNullOrEmpty(from) || String.IsNullOrEmpty(to)) return;
            string key = PairKey(from, to);
            if (worker.IsBusy)
            {
                refreshPending = true;
                return;
            }
            if (from == to)
            {
                currentQuote = new CurrencyQuoteResult { From = from, To = to, Rate = 1.0, RetrievedAt = DateTime.Now, IsSameCurrency = true };
                UpdateConversion();
                ShowQuoteStatus(currentQuote);
                return;
            }

            CurrencyQuoteResult cached;
            if (!force && quoteCache.TryGetValue(key, out cached) && DateTime.Now - cached.RetrievedAt < TimeSpan.FromMinutes(15))
            {
                currentQuote = cached;
                UpdateConversion();
                ShowQuoteStatus(currentQuote);
                return;
            }
            if (!quoteCache.TryGetValue(key, out currentQuote)) currentQuote = null;
            workingKey = key;
            refreshButton.Enabled = false;
            statusLabel.ForeColor = Color.FromArgb(239, 204, 139);
            statusLabel.Text = "Consultando a cotação de " + from + " para " + to + "…";
            if (currentQuote != null) UpdateConversion();
            else convertedLabel.Text = "—";
            worker.RunWorkerAsync(new CurrencyQuoteInput { From = from, To = to });
        }

        private static CurrencyQuoteResult DownloadQuote(string from, string to)
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            string url = "https://api.frankfurter.dev/v2/rate/" + from.ToLowerInvariant() + "/" + to.ToLowerInvariant();
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "GET";
            request.Accept = "application/json";
            request.UserAgent = "RunasCalculator/1.4";
            request.Timeout = 12000;
            request.ReadWriteTimeout = 12000;
            using (WebResponse response = request.GetResponse())
            using (Stream stream = response.GetResponseStream())
            {
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(FrankfurterRateResponse));
                FrankfurterRateResponse data = serializer.ReadObject(stream) as FrankfurterRateResponse;
                if (data == null || data.Rate <= 0 || Double.IsNaN(data.Rate) || Double.IsInfinity(data.Rate))
                    throw new InvalidDataException("A fonte retornou uma cotação inválida.");
                DateTime rateDate;
                DateTime? effectiveDate = DateTime.TryParseExact(data.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out rateDate)
                    ? (DateTime?)rateDate
                    : null;
                return new CurrencyQuoteResult
                {
                    From = from,
                    To = to,
                    Rate = data.Rate,
                    RateDate = effectiveDate,
                    RetrievedAt = DateTime.Now
                };
            }
        }

        private void QuoteWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            refreshButton.Enabled = true;
            if (e.Error != null)
            {
                CurrencyQuoteResult cached;
                if (!String.IsNullOrEmpty(workingKey) && quoteCache.TryGetValue(workingKey, out cached))
                {
                    currentQuote = cached;
                    UpdateConversion();
                    statusLabel.ForeColor = Color.FromArgb(233, 176, 124);
                    statusLabel.Text = "Não consegui atualizar. Mostrando a cotação consultada em " + cached.RetrievedAt.ToString("dd/MM/yyyy 'às' HH:mm", FinanceUi.Brazilian) + ".";
                }
                else
                {
                    currentQuote = null;
                    convertedLabel.Text = "—";
                    rateLabel.Text = "Cotação indisponível.";
                    statusLabel.ForeColor = Color.FromArgb(233, 132, 116);
                    statusLabel.Text = "Não consegui consultar agora. Confira a internet e tente atualizar novamente.";
                }
            }
            else
            {
                CurrencyQuoteResult quote = e.Result as CurrencyQuoteResult;
                if (quote != null)
                {
                    quoteCache[PairKey(quote.From, quote.To)] = quote;
                    currentQuote = quote;
                    UpdateConversion();
                    ShowQuoteStatus(quote);
                }
            }
            workingKey = null;
            if (refreshPending)
            {
                refreshPending = false;
                RequestQuote(false);
            }
        }

        private void ShowQuoteStatus(CurrencyQuoteResult quote)
        {
            statusLabel.ForeColor = Color.FromArgb(133, 157, 164);
            if (quote.IsSameCurrency)
                statusLabel.Text = "Consulta local: moedas iguais têm taxa 1 para 1.";
            else
                statusLabel.Text = "Consultado " + quote.RetrievedAt.ToString("dd/MM/yyyy 'às' HH:mm", FinanceUi.Brazilian) +
                    " (horário local) · taxa publicada em " + (quote.RateDate.HasValue ? quote.RateDate.Value.ToString("dd/MM/yyyy", FinanceUi.Brazilian) : "data não informada") + ".";
        }

        private void UpdateConversion()
        {
            double amount;
            if (!FinanceUi.TryParseNumber(amountBox.Text, out amount))
            {
                convertedLabel.Text = "Digite um valor válido";
                rateLabel.Text = "";
                return;
            }
            if (currentQuote == null || currentQuote.From != SelectedFrom || currentQuote.To != SelectedTo)
            {
                convertedLabel.Text = "—";
                rateLabel.Text = "Aguardando a taxa de câmbio.";
                return;
            }
            double converted = amount * currentQuote.Rate;
            convertedLabel.Text = converted.ToString("N2", FinanceUi.Brazilian) + " " + currentQuote.To;
            rateLabel.Text = "1 " + currentQuote.From + " = " + currentQuote.Rate.ToString("N6", FinanceUi.Brazilian) + " " + currentQuote.To;
            ((SmoothValueLabel)convertedLabel).Pulse();
        }
    }

    [DataContract]
    internal sealed class FrankfurterRateResponse
    {
        [DataMember(Name = "date")]
        public string Date { get; set; }

        [DataMember(Name = "base")]
        public string Base { get; set; }

        [DataMember(Name = "quote")]
        public string Quote { get; set; }

        [DataMember(Name = "rate")]
        public double Rate { get; set; }
    }

    internal sealed class CurrencyQuoteInput
    {
        public string From { get; set; }
        public string To { get; set; }
    }

    internal sealed class CurrencyQuoteResult
    {
        public string From { get; set; }
        public string To { get; set; }
        public double Rate { get; set; }
        public DateTime? RateDate { get; set; }
        public DateTime RetrievedAt { get; set; }
        public bool IsSameCurrency { get; set; }
    }

    internal sealed class MeasurementConverterPage : Panel
    {
        private readonly ComboBox categoryBox;
        private readonly ComboBox fromBox;
        private readonly ComboBox toBox;
        private readonly TextBox valueBox;
        private readonly Label resultLabel;
        private readonly Label detailLabel;
        private readonly Label statusLabel;
        private MeasurementUnit[] activeUnits;
        private bool updatingUnits;

        public MeasurementConverterPage()
        {
            DoubleBuffered = true;
            BackColor = FinanceUi.Background;
            Label title = new Label();
            title.SetBounds(28, 24, 620, 38);
            title.Text = "CONVERSOR DE MEDIDAS";
            title.ForeColor = FinanceUi.Gold;
            title.Font = new Font("Georgia", 17F, FontStyle.Bold);
            Controls.Add(title);
            FinanceUi.AddLabel(this, "Converta temperatura, distância, peso e volume em poucos cliques.", 30, 63, 820, 24, false, 9F, false);

            Panel converterCard = new Panel();
            converterCard.SetBounds(28, 108, 860, 500);
            converterCard.BackColor = FinanceUi.Card;
            Controls.Add(converterCard);
            FinanceUi.AddLabel(converterCard, "GRANDEZA", 24, 20, 240, 18, true, 8F, true);
            categoryBox = FinanceUi.CreateCombo(new string[] { "Distância", "Peso", "Volume", "Temperatura" });
            categoryBox.SetBounds(24, 42, 250, 36);
            converterCard.Controls.Add(categoryBox);
            FinanceUi.AddLabel(converterCard, "VALOR", 300, 20, 240, 18, true, 8F, true);
            valueBox = FinanceUi.CreateInput("1");
            valueBox.SetBounds(300, 42, 250, 36);
            converterCard.Controls.Add(valueBox);

            FinanceUi.AddLabel(converterCard, "DE", 24, 112, 340, 18, true, 8F, true);
            fromBox = FinanceUi.CreateCombo(new string[0]);
            fromBox.SetBounds(24, 134, 340, 38);
            converterCard.Controls.Add(fromBox);
            Button swapButton = FinanceUi.CreateButton("⇄", Color.FromArgb(48, 71, 76));
            swapButton.SetBounds(400, 134, 60, 38);
            swapButton.Font = new Font("Segoe UI Symbol", 15F, FontStyle.Bold);
            swapButton.Click += delegate
            {
                int oldFrom = fromBox.SelectedIndex;
                int oldTo = toBox.SelectedIndex;
                fromBox.SelectedIndex = oldTo;
                toBox.SelectedIndex = oldFrom;
                CalculateConversion();
            };
            converterCard.Controls.Add(swapButton);
            FinanceUi.AddLabel(converterCard, "PARA", 496, 112, 340, 18, true, 8F, true);
            toBox = FinanceUi.CreateCombo(new string[0]);
            toBox.SetBounds(496, 134, 340, 38);
            converterCard.Controls.Add(toBox);

            Panel resultCard = new RoundedPanel();
            resultCard.SetBounds(24, 224, 812, 190);
            resultCard.BackColor = FinanceUi.Raised;
            converterCard.Controls.Add(resultCard);
            FinanceUi.AddLabel(resultCard, "RESULTADO", 22, 18, 500, 22, true, 9F, true);
            resultLabel = new SmoothValueLabel();
            resultLabel.SetBounds(20, 53, 772, 70);
            resultLabel.Text = "—";
            resultLabel.ForeColor = Color.White;
            resultLabel.Font = new Font("Georgia", 26F, FontStyle.Bold);
            resultCard.Controls.Add(resultLabel);
            detailLabel = new Label();
            detailLabel.SetBounds(22, 139, 770, 24);
            detailLabel.Text = "";
            detailLabel.ForeColor = Color.FromArgb(180, 201, 194);
            detailLabel.Font = new Font("Segoe UI", 9F);
            resultCard.Controls.Add(detailLabel);
            FinanceUi.AddLabel(converterCard, "Conversões matemáticas; temperatura é calculada pela escala Celsius.", 24, 440, 812, 24, false, 8.5F, false);

            statusLabel = new Label();
            statusLabel.SetBounds(30, 632, 850, 26);
            statusLabel.Text = "Escolha a grandeza, informe o valor e selecione as unidades.";
            statusLabel.ForeColor = Color.FromArgb(133, 157, 164);
            statusLabel.Font = new Font("Segoe UI", 8.5F);
            Controls.Add(statusLabel);

            categoryBox.SelectedIndexChanged += delegate { ChangeCategory(); };
            valueBox.TextChanged += delegate { CalculateConversion(); };
            fromBox.SelectedIndexChanged += delegate { if (!updatingUnits) CalculateConversion(); };
            toBox.SelectedIndexChanged += delegate { if (!updatingUnits) CalculateConversion(); };
            ChangeCategory();
        }

        private void ChangeCategory()
        {
            if (fromBox == null || toBox == null) return;
            int category = categoryBox.SelectedIndex;
            if (category == 1)
            {
                activeUnits = new MeasurementUnit[] {
                    new MeasurementUnit("Miligramas (mg)", 0.000001),
                    new MeasurementUnit("Gramas (g)", 0.001),
                    new MeasurementUnit("Quilogramas (kg)", 1.0),
                    new MeasurementUnit("Toneladas (t)", 1000.0),
                    new MeasurementUnit("Onças (oz)", 0.028349523125),
                    new MeasurementUnit("Libras (lb)", 0.45359237)
                };
            }
            else if (category == 2)
            {
                activeUnits = new MeasurementUnit[] {
                    new MeasurementUnit("Mililitros (mL)", 0.001),
                    new MeasurementUnit("Litros (L)", 1.0),
                    new MeasurementUnit("Metros cúbicos (m³)", 1000.0),
                    new MeasurementUnit("Colheres de chá (tsp)", 0.00492892159375),
                    new MeasurementUnit("Colheres de sopa (tbsp)", 0.01478676478125),
                    new MeasurementUnit("Galões americanos (gal)", 3.785411784)
                };
            }
            else if (category == 3)
            {
                activeUnits = new MeasurementUnit[] {
                    new MeasurementUnit("Celsius (°C)", 1.0),
                    new MeasurementUnit("Fahrenheit (°F)", 1.0),
                    new MeasurementUnit("Kelvin (K)", 1.0)
                };
            }
            else
            {
                activeUnits = new MeasurementUnit[] {
                    new MeasurementUnit("Milímetros (mm)", 0.001),
                    new MeasurementUnit("Centímetros (cm)", 0.01),
                    new MeasurementUnit("Metros (m)", 1.0),
                    new MeasurementUnit("Quilômetros (km)", 1000.0),
                    new MeasurementUnit("Polegadas (in)", 0.0254),
                    new MeasurementUnit("Pés (ft)", 0.3048),
                    new MeasurementUnit("Milhas (mi)", 1609.344)
                };
            }

            updatingUnits = true;
            fromBox.BeginUpdate();
            toBox.BeginUpdate();
            fromBox.Items.Clear();
            toBox.Items.Clear();
            foreach (MeasurementUnit unit in activeUnits)
            {
                fromBox.Items.Add(unit.Name);
                toBox.Items.Add(unit.Name);
            }
            fromBox.SelectedIndex = 0;
            toBox.SelectedIndex = activeUnits.Length > 2 ? 2 : 1;
            fromBox.EndUpdate();
            toBox.EndUpdate();
            updatingUnits = false;
            CalculateConversion();
        }

        private void CalculateConversion()
        {
            if (activeUnits == null || activeUnits.Length == 0 || fromBox.SelectedIndex < 0 || toBox.SelectedIndex < 0) return;
            double value;
            if (!FinanceUi.TryParseNumber(valueBox.Text, out value))
            {
                resultLabel.Text = "Digite um valor válido";
                detailLabel.Text = "";
                return;
            }
            bool temperature = categoryBox.SelectedIndex == 3;
            if (!temperature && value < 0)
            {
                resultLabel.Text = "Use um valor igual ou maior que zero";
                detailLabel.Text = "";
                return;
            }

            double converted;
            if (temperature)
            {
                double celsius = fromBox.SelectedIndex == 1 ? (value - 32.0) * 5.0 / 9.0 :
                    fromBox.SelectedIndex == 2 ? value - 273.15 : value;
                if (celsius < -273.15)
                {
                    resultLabel.Text = "Abaixo do zero absoluto";
                    detailLabel.Text = "Confira o valor da temperatura.";
                    return;
                }
                converted = toBox.SelectedIndex == 1 ? celsius * 9.0 / 5.0 + 32.0 :
                    toBox.SelectedIndex == 2 ? celsius + 273.15 : celsius;
            }
            else
            {
                double baseValue = value * activeUnits[fromBox.SelectedIndex].Factor;
                converted = baseValue / activeUnits[toBox.SelectedIndex].Factor;
            }

            resultLabel.Text = converted.ToString("G10", FinanceUi.Brazilian) + " " + UnitShortName(activeUnits[toBox.SelectedIndex].Name);
            detailLabel.Text = value.ToString("G10", FinanceUi.Brazilian) + " " + UnitShortName(activeUnits[fromBox.SelectedIndex].Name) +
                "  =  " + converted.ToString("G10", FinanceUi.Brazilian) + " " + UnitShortName(activeUnits[toBox.SelectedIndex].Name);
            ((SmoothValueLabel)resultLabel).Pulse();
            statusLabel.ForeColor = Color.FromArgb(133, 157, 164);
            statusLabel.Text = "Conversão calculada localmente; não precisa de conexão com a internet.";
        }

        private static string UnitShortName(string unitName)
        {
            int open = unitName.LastIndexOf('(');
            int close = unitName.LastIndexOf(')');
            return open >= 0 && close > open ? unitName.Substring(open + 1, close - open - 1) : unitName;
        }

        private sealed class MeasurementUnit
        {
            public string Name { get; private set; }
            public double Factor { get; private set; }
            public MeasurementUnit(string name, double factor) { Name = name; Factor = factor; }
        }
    }

    internal sealed class RetirementPage : Panel
    {
        private readonly TextBox incomeBox;
        private readonly TextBox currentReserveBox;
        private readonly TextBox monthlyDepositBox;
        private readonly TextBox accumulationRateBox;
        private readonly TextBox retirementRateBox;
        private readonly TextBox yearsToRetireBox;
        private readonly TextBox yearsReceivingBox;
        private readonly Label contributionCaption;
        private readonly Label monthlyDepositNeededLabel;
        private readonly Label targetReserveLabel;
        private readonly Label timeNeededLabel;
        private readonly Label statusLabel;
        private readonly DataGridView projectionGrid;

        public RetirementPage()
        {
            DoubleBuffered = true;
            BackColor = FinanceUi.Background;
            Label title = new Label();
            title.SetBounds(28, 24, 700, 38);
            title.Text = "PLANO DE APOSENTADORIA";
            title.ForeColor = FinanceUi.Gold;
            title.Font = new Font("Georgia", 17F, FontStyle.Bold);
            Controls.Add(title);
            FinanceUi.AddLabel(this, "Planeje a renda mensal desejada, o aporte e o tempo até alcançar sua reserva.", 30, 63, 840, 24, false, 9F, false);

            Panel inputCard = new RoundedPanel();
            inputCard.SetBounds(28, 104, 300, 520);
            inputCard.BackColor = FinanceUi.Card;
            Controls.Add(inputCard);
            FinanceUi.AddLabel(inputCard, "SEU PLANO", 20, 16, 260, 22, true, 9F, true);

            FinanceUi.AddLabel(inputCard, "RENDA MENSAL DESEJADA (R$)", 20, 48, 260, 18, true, 7.7F, true);
            incomeBox = FinanceUi.CreateInput("5000");
            FinanceUi.FormatMoneyInput(incomeBox);
            incomeBox.SetBounds(20, 68, 260, 32);
            inputCard.Controls.Add(incomeBox);

            FinanceUi.AddLabel(inputCard, "RESERVA ATUAL (R$)", 20, 106, 260, 18, true, 7.7F, true);
            currentReserveBox = FinanceUi.CreateInput("0");
            FinanceUi.FormatMoneyInput(currentReserveBox);
            currentReserveBox.SetBounds(20, 126, 260, 32);
            inputCard.Controls.Add(currentReserveBox);

            FinanceUi.AddLabel(inputCard, "APORTE MENSAL QUE CABE NO SEU PLANO (R$)", 20, 164, 260, 18, true, 7.2F, true);
            monthlyDepositBox = FinanceUi.CreateInput("1000");
            FinanceUi.FormatMoneyInput(monthlyDepositBox);
            monthlyDepositBox.SetBounds(20, 184, 260, 32);
            inputCard.Controls.Add(monthlyDepositBox);

            FinanceUi.AddLabel(inputCard, "RENDIMENTO REAL AO ANO (%)", 20, 222, 124, 18, true, 7F, true);
            accumulationRateBox = FinanceUi.CreateInput("5");
            accumulationRateBox.SetBounds(20, 242, 124, 32);
            inputCard.Controls.Add(accumulationRateBox);
            FinanceUi.AddLabel(inputCard, "REND. REAL NA APOS. (%)", 156, 222, 124, 18, true, 7F, true);
            retirementRateBox = FinanceUi.CreateInput("3");
            retirementRateBox.SetBounds(156, 242, 124, 32);
            inputCard.Controls.Add(retirementRateBox);

            FinanceUi.AddLabel(inputCard, "ANOS ATÉ APOSENTAR", 20, 280, 124, 18, true, 7F, true);
            yearsToRetireBox = FinanceUi.CreateInput("20");
            yearsToRetireBox.SetBounds(20, 300, 124, 32);
            inputCard.Controls.Add(yearsToRetireBox);
            FinanceUi.AddLabel(inputCard, "ANOS RECEBENDO RENDA", 156, 280, 124, 18, true, 7F, true);
            yearsReceivingBox = FinanceUi.CreateInput("25");
            yearsReceivingBox.SetBounds(156, 300, 124, 32);
            inputCard.Controls.Add(yearsReceivingBox);

            Button calculateButton = FinanceUi.CreateButton("Calcular plano", Color.FromArgb(170, 112, 53));
            calculateButton.SetBounds(20, 352, 150, 40);
            calculateButton.Click += delegate { CalculatePlan(); };
            inputCard.Controls.Add(calculateButton);
            Button clearButton = FinanceUi.CreateButton("Limpar", Color.FromArgb(48, 71, 76));
            clearButton.SetBounds(180, 352, 100, 40);
            clearButton.Click += delegate { ClearPlan(); };
            inputCard.Controls.Add(clearButton);

            FinanceUi.AddLabel(inputCard, "Taxas reais já descontam a inflação. Os valores representam o poder de compra de hoje; aportes considerados no fim de cada mês.", 20, 414, 260, 78, false, 8F, false);
            incomeBox.KeyDown += InputKeyDown;
            currentReserveBox.KeyDown += InputKeyDown;
            monthlyDepositBox.KeyDown += InputKeyDown;
            accumulationRateBox.KeyDown += InputKeyDown;
            retirementRateBox.KeyDown += InputKeyDown;
            yearsToRetireBox.KeyDown += InputKeyDown;
            yearsReceivingBox.KeyDown += InputKeyDown;

            Panel resultCard = new RoundedPanel();
            resultCard.SetBounds(350, 104, 538, 150);
            resultCard.BackColor = FinanceUi.Raised;
            Controls.Add(resultCard);
            contributionCaption = new Label();
            contributionCaption.SetBounds(22, 18, 490, 22);
            contributionCaption.Text = "APORTE MENSAL SUGERIDO";
            contributionCaption.ForeColor = FinanceUi.Gold;
            contributionCaption.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            resultCard.Controls.Add(contributionCaption);
            monthlyDepositNeededLabel = new SmoothValueLabel();
            monthlyDepositNeededLabel.SetBounds(20, 46, 490, 58);
            monthlyDepositNeededLabel.Text = "R$ 0,00";
            monthlyDepositNeededLabel.ForeColor = Color.White;
            monthlyDepositNeededLabel.Font = new Font("Georgia", 25F, FontStyle.Bold);
            resultCard.Controls.Add(monthlyDepositNeededLabel);
            Label resultNote = new Label();
            resultNote.SetBounds(22, 112, 490, 20);
            resultNote.Text = "Valor estimado para atingir a reserva no prazo escolhido.";
            resultNote.ForeColor = Color.FromArgb(180, 201, 194);
            resultNote.Font = new Font("Segoe UI", 8.5F);
            resultCard.Controls.Add(resultNote);

            Panel reserveCard = FinanceUi.CreateMetricCard(350, 270, 260, 100, "RESERVA PARA A RENDA", out targetReserveLabel);
            Controls.Add(reserveCard);
            Panel timeCard = FinanceUi.CreateMetricCard(628, 270, 260, 100, "TEMPO COM SEU APORTE", out timeNeededLabel);
            Controls.Add(timeCard);
            FinanceUi.AddLabel(this, "PROJEÇÃO ANUAL COM O APORTE SUGERIDO", 350, 390, 520, 22, true, 9F, true);
            projectionGrid = FinanceUi.CreateGrid(new string[] { "ANO", "SALDO INICIAL", "APORTES", "RENDIMENTO", "SALDO FINAL" });
            projectionGrid.SetBounds(350, 416, 538, 230);
            projectionGrid.Columns[0].FillWeight = 35;
            projectionGrid.Columns[1].FillWeight = 92;
            projectionGrid.Columns[2].FillWeight = 72;
            projectionGrid.Columns[3].FillWeight = 82;
            projectionGrid.Columns[4].FillWeight = 92;
            Controls.Add(projectionGrid);
            statusLabel = new Label();
            statusLabel.SetBounds(350, 654, 538, 28);
            statusLabel.Text = "Estimativa matemática; rendimentos futuros e regras tributárias podem variar.";
            statusLabel.ForeColor = Color.FromArgb(133, 157, 164);
            statusLabel.Font = new Font("Segoe UI", 8.5F);
            Controls.Add(statusLabel);
            CalculatePlan();
        }

        private void InputKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                CalculatePlan();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void CalculatePlan()
        {
            double monthlyIncome;
            double currentReserve;
            double plannedDeposit;
            double accumulationAnnualRate;
            double retirementAnnualRate;
            int yearsToRetire;
            int yearsReceiving;
            if (!FinanceUi.TryParseNumber(incomeBox.Text, out monthlyIncome) || monthlyIncome <= 0 || monthlyIncome > 1000000000.0)
            {
                ShowError("Informe uma renda mensal válida, maior que zero.");
                return;
            }
            if (!FinanceUi.TryParseNumber(currentReserveBox.Text, out currentReserve) || currentReserve < 0 || currentReserve > 1000000000000000.0)
            {
                ShowError("Informe uma reserva atual válida, igual ou maior que zero.");
                return;
            }
            if (!FinanceUi.TryParseNumber(monthlyDepositBox.Text, out plannedDeposit) || plannedDeposit < 0 || plannedDeposit > 1000000000000.0)
            {
                ShowError("Informe um aporte mensal válido, igual ou maior que zero.");
                return;
            }
            if (!FinanceUi.TryParseNumber(accumulationRateBox.Text, out accumulationAnnualRate) || accumulationAnnualRate <= -50 || accumulationAnnualRate > 100)
            {
                ShowError("O rendimento real anual deve ficar entre -50% e 100%.");
                return;
            }
            if (!FinanceUi.TryParseNumber(retirementRateBox.Text, out retirementAnnualRate) || retirementAnnualRate <= -50 || retirementAnnualRate > 100)
            {
                ShowError("O rendimento na aposentadoria deve ficar entre -50% e 100% ao ano.");
                return;
            }
            if (!Int32.TryParse(yearsToRetireBox.Text.Trim(), NumberStyles.Integer, FinanceUi.Brazilian, out yearsToRetire) || yearsToRetire < 1 || yearsToRetire > 50)
            {
                ShowError("Informe de 1 a 50 anos até a aposentadoria.");
                return;
            }
            if (!Int32.TryParse(yearsReceivingBox.Text.Trim(), NumberStyles.Integer, FinanceUi.Brazilian, out yearsReceiving) || yearsReceiving < 1 || yearsReceiving > 50)
            {
                ShowError("Informe de 1 a 50 anos de renda na aposentadoria.");
                return;
            }

            int savingMonths = yearsToRetire * 12;
            int paymentMonths = yearsReceiving * 12;
            double monthlyGrowthRate = Math.Pow(1.0 + accumulationAnnualRate / 100.0, 1.0 / 12.0) - 1.0;
            double monthlyRetirementRate = Math.Pow(1.0 + retirementAnnualRate / 100.0, 1.0 / 12.0) - 1.0;
            double retirementGrowth = Math.Pow(1.0 + monthlyRetirementRate, paymentMonths);
            double retirementAnnuity = Math.Abs(monthlyRetirementRate) < 1e-12
                ? paymentMonths
                : (retirementGrowth - 1.0) / monthlyRetirementRate;
            double targetReserve = monthlyIncome * retirementAnnuity;
            double growthToRetirement = Math.Pow(1.0 + monthlyGrowthRate, savingMonths);
            double contributionAnnuity = Math.Abs(monthlyGrowthRate) < 1e-12
                ? savingMonths
                : (growthToRetirement - 1.0) / monthlyGrowthRate;
            double currentAtRetirement = currentReserve * growthToRetirement;
            double suggestedContribution = Math.Max(0.0, (targetReserve - currentAtRetirement) / contributionAnnuity);
            if (Double.IsNaN(targetReserve) || Double.IsInfinity(targetReserve) || Double.IsNaN(suggestedContribution) || Double.IsInfinity(suggestedContribution))
            {
                ShowError("Esse resultado ficou grande demais. Revise as taxas e o prazo.");
                return;
            }

            int monthsToGoal = currentReserve >= targetReserve ? 0 : -1;
            double balanceAtCurrentDeposit = currentReserve;
            for (int month = 1; month <= 600 && monthsToGoal < 0; month++)
            {
                balanceAtCurrentDeposit = balanceAtCurrentDeposit * (1.0 + monthlyGrowthRate) + plannedDeposit;
                if (balanceAtCurrentDeposit >= targetReserve) monthsToGoal = month;
            }

            contributionCaption.Text = "APORTE MENSAL PARA APOSENTAR EM " + yearsToRetire.ToString(FinanceUi.Brazilian) + " ANOS";
            monthlyDepositNeededLabel.Text = FinanceUi.FormatMoney(suggestedContribution);
            targetReserveLabel.Text = FinanceUi.FormatMoney(targetReserve);
            timeNeededLabel.Text = monthsToGoal == 0 ? "Já alcançada" : monthsToGoal > 0 ? FormatDuration(monthsToGoal) : "Mais de 50 anos";
            ((SmoothValueLabel)monthlyDepositNeededLabel).Pulse();
            ((SmoothValueLabel)targetReserveLabel).Pulse();
            ((SmoothValueLabel)timeNeededLabel).Pulse();
            BuildProjection(currentReserve, monthlyGrowthRate, suggestedContribution, yearsToRetire);

            statusLabel.ForeColor = Color.FromArgb(133, 157, 164);
            statusLabel.Text = "Renda em valores de hoje · renda prevista por " + yearsReceiving.ToString(FinanceUi.Brazilian) + " anos · aportes no fim do mês.";
        }

        private void BuildProjection(double currentReserve, double monthlyRate, double contribution, int years)
        {
            projectionGrid.Rows.Clear();
            double balance = currentReserve;
            for (int year = 1; year <= years; year++)
            {
                double opening = balance;
                double annualContributions = 0.0;
                double annualReturn = 0.0;
                for (int month = 0; month < 12; month++)
                {
                    double interest = balance * monthlyRate;
                    annualReturn += interest;
                    balance += interest + contribution;
                    annualContributions += contribution;
                }
                int row = projectionGrid.Rows.Add(
                    year.ToString(FinanceUi.Brazilian),
                    FinanceUi.FormatMoney(opening),
                    FinanceUi.FormatMoney(annualContributions),
                    FinanceUi.FormatMoney(annualReturn),
                    FinanceUi.FormatMoney(balance));
                projectionGrid.Rows[row].Cells[0].Style.ForeColor = FinanceUi.Gold;
            }
        }

        private static string FormatDuration(int months)
        {
            int years = months / 12;
            int remainingMonths = months % 12;
            if (years == 0) return months.ToString(FinanceUi.Brazilian) + (months == 1 ? " mês" : " meses");
            if (remainingMonths == 0) return years.ToString(FinanceUi.Brazilian) + (years == 1 ? " ano" : " anos");
            return years.ToString(FinanceUi.Brazilian) + " anos e " + remainingMonths.ToString(FinanceUi.Brazilian) + " meses";
        }

        private void ClearPlan()
        {
            incomeBox.Text = "5000";
            currentReserveBox.Text = "0";
            monthlyDepositBox.Text = "1000";
            accumulationRateBox.Text = "5";
            retirementRateBox.Text = "3";
            yearsToRetireBox.Text = "20";
            yearsReceivingBox.Text = "25";
            CalculatePlan();
        }

        private void ShowError(string message)
        {
            statusLabel.Text = message;
            statusLabel.ForeColor = Color.FromArgb(233, 132, 116);
        }
    }

    internal sealed class RoundButton : SmoothButton
    {
        public int CornerRadius { get; set; }

        public RoundButton()
        {
            CornerRadius = 14;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Width > 0 && Height > 0)
                Region = new Region(MainForm.RoundedRectangle(new Rectangle(0, 0, Width, Height), Math.Min(CornerRadius, Math.Min(Width, Height) / 2)));
        }

    }

    internal sealed class BrandMark : Control
    {
        public BrandMark()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Color.FromArgb(13, 22, 30);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Point[] shield = { new Point(28, 3), new Point(51, 12), new Point(48, 37), new Point(28, 59), new Point(8, 37), new Point(5, 12) };
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(27, 47, 55))) g.FillPolygon(fill, shield);
            using (Pen outline = new Pen(Color.FromArgb(202, 155, 87), 2.2F)) g.DrawPolygon(outline, shield);
            using (Pen rune = new Pen(Color.FromArgb(239, 204, 139), 2.3F))
            {
                rune.StartCap = LineCap.Round; rune.EndCap = LineCap.Round;
                g.DrawLine(rune, 28, 14, 28, 46);
                g.DrawLine(rune, 28, 18, 39, 26); g.DrawLine(rune, 39, 26, 28, 30);
                g.DrawLine(rune, 28, 32, 17, 40); g.DrawLine(rune, 17, 40, 28, 44);
            }
        }
    }

    internal sealed class VikingBackdrop : Control
    {
        public VikingBackdrop()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Color.FromArgb(13, 22, 30);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Rectangle bounds = ClientRectangle;
            if (bounds.Width < 1 || bounds.Height < 1) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (LinearGradientBrush background = new LinearGradientBrush(bounds, Color.FromArgb(13, 22, 30), Color.FromArgb(22, 39, 45), 35F))
                e.Graphics.FillRectangle(background, bounds);
            using (Pen divider = new Pen(Color.FromArgb(36, 202, 155, 87), 1F))
            {
                e.Graphics.DrawLine(divider, 24, 98, Width - 24, 98);
                e.Graphics.DrawLine(divider, 24, Height - 18, Width - 24, Height - 18);
            }
            using (Pen rune = new Pen(Color.FromArgb(20, 239, 204, 139), 1.4F))
            {
                for (int x = 22; x < Width; x += 34) { e.Graphics.DrawLine(rune, x, 103, x + 4, 109); e.Graphics.DrawLine(rune, x + 4, 109, x, 115); }
                for (int x = 30; x < Width; x += 52) { e.Graphics.DrawLine(rune, x, Height - 54, x + 8, Height - 46); e.Graphics.DrawLine(rune, x + 8, Height - 46, x, Height - 38); }
            }
            DrawIronFrame(e.Graphics);
        }

        private void DrawIronFrame(Graphics g)
        {
            using (Pen shadow = new Pen(Color.FromArgb(150, 3, 8, 12), 8F))
            using (Pen steel = new Pen(Color.FromArgb(172, 187, 183), 2F))
            using (Pen bronze = new Pen(Color.FromArgb(174, 126, 68), 1F))
            using (SolidBrush rivet = new SolidBrush(Color.FromArgb(196, 202, 189)))
            using (SolidBrush spikeFill = new SolidBrush(Color.FromArgb(89, 111, 115)))
            {
                g.DrawRectangle(shadow, 8, 8, Width - 16, Height - 16);
                g.DrawRectangle(steel, 9, 9, Width - 18, Height - 18);
                g.DrawRectangle(bronze, 13, 13, Width - 26, Height - 26);
                for (int x = 34; x < Width - 34; x += 86) { g.FillEllipse(rivet, x - 2, 8, 5, 5); g.FillEllipse(rivet, x - 2, Height - 13, 5, 5); }
                for (int y = 42; y < Height - 34; y += 84) { g.FillEllipse(rivet, 8, y - 2, 5, 5); g.FillEllipse(rivet, Width - 13, y - 2, 5, 5); }
                Point[] spike = new Point[3];
                for (int y = 118; y < Height - 72; y += 158)
                {
                    spike[0] = new Point(10, y - 12); spike[1] = new Point(0, y); spike[2] = new Point(10, y + 12); g.FillPolygon(spikeFill, spike); g.DrawPolygon(steel, spike);
                    spike[0] = new Point(Width - 10, y - 12); spike[1] = new Point(Width, y); spike[2] = new Point(Width - 10, y + 12); g.FillPolygon(spikeFill, spike); g.DrawPolygon(steel, spike);
                }
                for (int x = 92; x < Width - 50; x += 170) { spike[0] = new Point(x - 10, Height - 10); spike[1] = new Point(x, Height - 1); spike[2] = new Point(x + 10, Height - 10); g.FillPolygon(spikeFill, spike); g.DrawPolygon(steel, spike); }
            }
        }
    }

    internal sealed class VikingMascot : Control
    {
        private readonly List<Image> frames = new List<Image>();
        private readonly Timer timer;
        private int frameIndex;
        private int ticksRemaining;

        public VikingMascot()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Color.FromArgb(23, 38, 47);
            for (int i = 0; i < 4; i++)
            {
                using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("viking_" + i.ToString(CultureInfo.InvariantCulture) + ".png"))
                {
                    if (stream == null) break;
                    using (Bitmap bitmap = new Bitmap(stream)) frames.Add(new Bitmap(bitmap));
                }
            }
            timer = new Timer(); timer.Interval = 110; timer.Tick += delegate { if (ticksRemaining <= 0) { timer.Stop(); frameIndex = 0; Invalidate(); return; } frameIndex = (frameIndex + 1) % Math.Max(1, frames.Count); ticksRemaining--; Invalidate(); };
        }

        public void Celebrate()
        {
            if (frames.Count < 2) return;
            frameIndex = 0; ticksRemaining = 7; timer.Stop(); timer.Start(); Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            Rectangle r = new Rectangle(4, 4, Width - 8, Height - 8);
            using (GraphicsPath shadowPath = MainForm.RoundedRectangle(new Rectangle(7, 8, Width - 12, Height - 12), 16))
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(90, 2, 7, 10)))
                e.Graphics.FillPath(shadow, shadowPath);
            using (GraphicsPath path = MainForm.RoundedRectangle(r, 16))
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(28, 46, 53)))
            using (Pen outerTrim = new Pen(Color.FromArgb(196, 146, 77), 1.5F))
            using (Pen innerTrim = new Pen(Color.FromArgb(75, 239, 204, 139), 1F))
            {
                e.Graphics.FillPath(fill, path); e.Graphics.DrawPath(outerTrim, path);
                Rectangle inner = new Rectangle(8, 8, Width - 16, Height - 16);
                using (GraphicsPath innerPath = MainForm.RoundedRectangle(inner, 12)) e.Graphics.DrawPath(innerTrim, innerPath);
            }
            using (GraphicsPath glowPath = new GraphicsPath())
            {
                glowPath.AddEllipse(Width / 2 - 62, 28, 124, 124);
                using (PathGradientBrush glow = new PathGradientBrush(glowPath))
                {
                    glow.CenterColor = Color.FromArgb(48, 218, 157, 83);
                    glow.SurroundColors = new Color[] { Color.FromArgb(0, 218, 157, 83) };
                    e.Graphics.FillPath(glow, glowPath);
                }
            }
            if (frames.Count > 0)
            {
                Image frame = frames[Math.Min(frameIndex, frames.Count - 1)];
                float availableWidth = Width - 22F, availableHeight = Height - 24F;
                float scale = Math.Min(availableWidth / frame.Width, availableHeight / frame.Height);
                float drawWidth = frame.Width * scale, drawHeight = frame.Height * scale;
                float x = (Width - drawWidth) / 2F, y = (Height - drawHeight) / 2F;
                e.Graphics.DrawImage(frame, x, y, drawWidth, drawHeight);
            }
            else DrawFallback(e.Graphics);
        }

        private void DrawFallback(Graphics g)
        {
            using (SolidBrush skin = new SolidBrush(Color.FromArgb(197, 155, 111)))
            using (SolidBrush beard = new SolidBrush(Color.FromArgb(119, 63, 37)))
            using (SolidBrush helmet = new SolidBrush(Color.FromArgb(161, 170, 164)))
            using (Pen line = new Pen(Color.FromArgb(231, 203, 148), 2F))
            {
                g.FillEllipse(skin, 27, 22, 30, 33); g.FillPie(beard, 26, 34, 32, 37, 0, 180); g.FillPie(helmet, 22, 12, 40, 26, 180, 180);
                g.DrawLine(line, 22, 25, 14, 17); g.DrawLine(line, 62, 25, 70, 17); g.DrawArc(line, 36, 34, 12, 14, 10, 160);
                using (SolidBrush eye = new SolidBrush(Color.FromArgb(40, 29, 24))) { g.FillEllipse(eye, 33, 32, 4, 3); g.FillEllipse(eye, 47, 32, 4, 3); }
                if (ticksRemaining > 0) { using (SolidBrush mouth = new SolidBrush(Color.FromArgb(62, 21, 17))) g.FillEllipse(mouth, 39, 40, 9, 12); }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { timer.Dispose(); foreach (Image image in frames) image.Dispose(); }
            base.Dispose(disposing);
        }
    }

}

