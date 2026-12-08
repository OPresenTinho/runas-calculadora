using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Windows.Forms;

namespace Calculadora
{
    [DataContract]
    internal sealed class ExpenseEntry
    {
        [DataMember] public string Id { get; set; }
        [DataMember] public string Description { get; set; }
        [DataMember] public string Category { get; set; }
        [DataMember] public double Amount { get; set; }
        [DataMember] public DateTime Date { get; set; }
    }

    [DataContract]
    internal sealed class BudgetSettings
    {
        [DataMember] public double MonthlyIncome { get; set; }
        [DataMember] public double MonthlySavingsGoal { get; set; }
    }

    internal sealed class FinanceToolsPage : Panel
    {
        private static readonly string[] Categories = new string[] { "Moradia", "Alimentação", "Transporte", "Saúde", "Lazer", "Educação", "Contas", "Outros" };
        private readonly List<ExpenseEntry> expenses = new List<ExpenseEntry>();
        private readonly List<LoanOffer> loanOffers = new List<LoanOffer>();
        private readonly List<double> investmentBalances = new List<double>();
        private readonly List<double> investmentContributions = new List<double>();
        private readonly string dataDirectory;
        private readonly string expensesPath;
        private readonly string budgetPath;
        private readonly Button[] navigationButtons = new Button[5];
        private readonly Panel[] pages = new Panel[5];
        private readonly DateTimePicker monthPicker;
        private readonly TextBox descriptionBox;
        private readonly TextBox expenseAmountBox;
        private readonly ComboBox categoryBox;
        private readonly DateTimePicker expenseDateBox;
        private readonly DataGridView expensesGrid;
        private Label expenseTotalLabel;
        private Label expenseCountLabel;
        private readonly TextBox incomeBox;
        private readonly TextBox savingsGoalBox;
        private readonly DataGridView categoryGrid;
        private Label plannedSpendLabel;
        private Label actualSpendLabel;
        private Label budgetBalanceLabel;
        private readonly Label budgetStatusLabel;
        private readonly TextBox offerNameBox;
        private readonly TextBox loanAmountBox;
        private readonly TextBox loanRateBox;
        private readonly TextBox loanMonthsBox;
        private readonly ComboBox loanMethodBox;
        private readonly DataGridView loanGrid;
        private readonly LoanComparisonChart loanChart;
        private readonly Label loanStatusLabel;
        private readonly TextBox investmentStartBox;
        private readonly TextBox investmentMonthlyBox;
        private readonly TextBox investmentRateBox;
        private readonly TextBox investmentYearsBox;
        private readonly Label investmentSummaryLabel;
        private readonly ProjectionChart projectionChart;
        private readonly ComboBox reportBox;
        private readonly ListBox reportPreview;
        private readonly Label exportStatusLabel;
        private readonly Label globalStatusLabel;
        private BudgetSettings budgetSettings = new BudgetSettings();
        private int selectedPage;

        public FinanceToolsPage()
        {
            DoubleBuffered = true;
            BackColor = FinanceUi.Background;
            dataDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RunasCalculator", "FinanceData");
            expensesPath = Path.Combine(dataDirectory, "expenses.json");
            budgetPath = Path.Combine(dataDirectory, "budget.json");
            LoadData();

            string[] navLabels = new string[] { "GASTOS", "ORÇAMENTO", "EMPRÉSTIMOS", "INVESTIMENTOS", "EXPORTAR" };
            int[] navWidths = new int[] { 128, 142, 160, 178, 132 };
            int navX = 14;
            for (int i = 0; i < navLabels.Length; i++)
            {
                Button button = FinanceUi.CreateButton(navLabels[i], i == 0 ? Color.FromArgb(170, 112, 53) : FinanceUi.Raised);
                button.SetBounds(navX, 5, navWidths[i], 36);
                button.Click += delegate(object sender, EventArgs e) { ShowToolPage(Array.IndexOf(navigationButtons, sender as Button)); };
                navigationButtons[i] = button;
                Controls.Add(button);
                navX += navWidths[i] + 8;
            }

            Label heading = new Label();
            heading.SetBounds(18, 48, 500, 28);
            heading.Text = "FINANÇAS PESSOAIS";
            heading.ForeColor = FinanceUi.Gold;
            heading.Font = new Font("Georgia", 14F, FontStyle.Bold);
            Controls.Add(heading);
            FinanceUi.AddLabel(this, "MÊS", 675, 50, 48, 20, true, 8F, true);
            monthPicker = new DateTimePicker();
            monthPicker.SetBounds(721, 47, 180, 28);
            monthPicker.Format = DateTimePickerFormat.Custom;
            monthPicker.CustomFormat = "MMMM yyyy";
            monthPicker.ShowUpDown = true;
            monthPicker.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            monthPicker.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            monthPicker.CalendarForeColor = FinanceUi.Text;
            monthPicker.ValueChanged += delegate { RefreshExpenseGrid(); RefreshBudgetView(); RefreshReportPreview(); };
            Controls.Add(monthPicker);

            globalStatusLabel = new Label();
            globalStatusLabel.SetBounds(18, 682, 875, 18);
            globalStatusLabel.ForeColor = FinanceUi.Muted;
            globalStatusLabel.Font = new Font("Segoe UI", 8F);
            Controls.Add(globalStatusLabel);

            for (int i = 0; i < pages.Length; i++)
            {
                pages[i] = new Panel();
                pages[i].SetBounds(14, 82, 892, 590);
                pages[i].BackColor = FinanceUi.Background;
                pages[i].Visible = false;
                Controls.Add(pages[i]);
            }

            descriptionBox = FinanceUi.CreateInput("");
            expenseAmountBox = FinanceUi.CreateInput("0,00");
            FinanceUi.FormatMoneyInput(expenseAmountBox);
            categoryBox = FinanceUi.CreateCombo(Categories);
            expenseDateBox = new DateTimePicker();
            expenseDateBox.Format = DateTimePickerFormat.Custom;
            expenseDateBox.CustomFormat = "dd/MM/yyyy";
            expenseDateBox.Font = new Font("Segoe UI", 9F);
            expenseDateBox.Value = DateTime.Today;
            expensesGrid = FinanceUi.CreateGrid(new string[] { "DATA", "CATEGORIA", "DESCRIÇÃO", "VALOR" });
            expensesGrid.Columns[0].FillWeight = 60;
            expensesGrid.Columns[1].FillWeight = 80;
            expensesGrid.Columns[2].FillWeight = 150;
            expensesGrid.Columns[3].FillWeight = 80;
            expenseTotalLabel = null;
            expenseCountLabel = null;
            BuildExpensesPage();

            incomeBox = FinanceUi.CreateInput(budgetSettings.MonthlyIncome.ToString("0.00", FinanceUi.Brazilian));
            savingsGoalBox = FinanceUi.CreateInput(budgetSettings.MonthlySavingsGoal.ToString("0.00", FinanceUi.Brazilian));
            FinanceUi.FormatMoneyInput(incomeBox);
            FinanceUi.FormatMoneyInput(savingsGoalBox);
            plannedSpendLabel = new Label();
            actualSpendLabel = new Label();
            budgetBalanceLabel = new Label();
            budgetStatusLabel = new Label();
            categoryGrid = FinanceUi.CreateGrid(new string[] { "CATEGORIA", "GASTOS DO MÊS", "% DOS GASTOS" });
            BuildBudgetPage();

            offerNameBox = FinanceUi.CreateInput("");
            loanAmountBox = FinanceUi.CreateInput("10000,00");
            loanRateBox = FinanceUi.CreateInput("1,50");
            loanMonthsBox = FinanceUi.CreateInput("24");
            FinanceUi.FormatMoneyInput(loanAmountBox);
            loanMethodBox = FinanceUi.CreateCombo(new string[] { "Price", "SAC" });
            loanGrid = FinanceUi.CreateGrid(new string[] { "PROPOSTA", "SISTEMA", "1ª PARCELA", "JUROS", "TOTAL PAGO" });
            loanGrid.Columns[0].FillWeight = 90;
            loanGrid.Columns[1].FillWeight = 48;
            loanGrid.Columns[2].FillWeight = 85;
            loanGrid.Columns[3].FillWeight = 85;
            loanGrid.Columns[4].FillWeight = 90;
            loanChart = new LoanComparisonChart();
            loanStatusLabel = new Label();
            BuildLoanPage();

            investmentStartBox = FinanceUi.CreateInput("10000,00");
            investmentMonthlyBox = FinanceUi.CreateInput("500,00");
            investmentRateBox = FinanceUi.CreateInput("0,80");
            investmentYearsBox = FinanceUi.CreateInput("10");
            FinanceUi.FormatMoneyInput(investmentStartBox);
            FinanceUi.FormatMoneyInput(investmentMonthlyBox);
            investmentSummaryLabel = new Label();
            projectionChart = new ProjectionChart();
            BuildInvestmentPage();

            reportBox = FinanceUi.CreateCombo(new string[] { "Gastos do mês", "Orçamento do mês", "Comparação de empréstimos", "Projeção de investimentos" });
            reportPreview = new ListBox();
            exportStatusLabel = new Label();
            BuildExportPage();

            ShowToolPage(0);
            RefreshExpenseGrid();
            RefreshBudgetView();
            CalculateInvestment();
            RefreshReportPreview();
        }

        private void BuildExpensesPage()
        {
            Panel page = pages[0];
            Panel card = CreateCard(0, 0, 270, 590);
            page.Controls.Add(card);
            FinanceUi.AddLabel(card, "NOVO LANÇAMENTO", 18, 17, 230, 20, true, 9F, true);
            FinanceUi.AddLabel(card, "DESCRIÇÃO", 18, 52, 230, 18, true, 8F, true);
            descriptionBox.SetBounds(18, 72, 234, 34);
            card.Controls.Add(descriptionBox);
            FinanceUi.AddLabel(card, "VALOR (R$)", 18, 120, 230, 18, true, 8F, true);
            expenseAmountBox.SetBounds(18, 140, 234, 34);
            card.Controls.Add(expenseAmountBox);
            FinanceUi.AddLabel(card, "CATEGORIA", 18, 188, 230, 18, true, 8F, true);
            categoryBox.SetBounds(18, 208, 234, 34);
            card.Controls.Add(categoryBox);
            FinanceUi.AddLabel(card, "DATA", 18, 256, 230, 18, true, 8F, true);
            expenseDateBox.SetBounds(18, 276, 234, 32);
            card.Controls.Add(expenseDateBox);
            Button addButton = FinanceUi.CreateButton("Adicionar gasto", Color.FromArgb(170, 112, 53));
            addButton.SetBounds(18, 326, 234, 42);
            addButton.Click += delegate { AddExpense(); };
            card.Controls.Add(addButton);
            Panel totalCard = FinanceUi.CreateMetricCard(18, 390, 234, 85, "TOTAL NO MÊS", out expenseTotalLabel);
            card.Controls.Add(totalCard);
            expenseCountLabel = new Label();
            expenseCountLabel.SetBounds(22, 486, 220, 24);
            expenseCountLabel.ForeColor = FinanceUi.Muted;
            expenseCountLabel.Font = new Font("Segoe UI", 8.5F);
            card.Controls.Add(expenseCountLabel);
            Button removeButton = FinanceUi.CreateButton("Excluir selecionado", FinanceUi.Raised);
            removeButton.SetBounds(18, 524, 234, 38);
            removeButton.Click += delegate { RemoveSelectedExpense(); };
            card.Controls.Add(removeButton);

            FinanceUi.AddLabel(page, "LANÇAMENTOS DO MÊS", 292, 4, 560, 22, true, 9F, true);
            expensesGrid.SetBounds(292, 32, 600, 530);
            page.Controls.Add(expensesGrid);
        }

        private void BuildBudgetPage()
        {
            Panel page = pages[1];
            Panel card = CreateCard(0, 0, 270, 460);
            page.Controls.Add(card);
            FinanceUi.AddLabel(card, "PLANEJE SEU MÊS", 18, 17, 230, 20, true, 9F, true);
            FinanceUi.AddLabel(card, "RENDA LÍQUIDA DO MÊS (R$)", 18, 54, 234, 18, true, 8F, true);
            incomeBox.SetBounds(18, 75, 234, 34);
            card.Controls.Add(incomeBox);
            FinanceUi.AddLabel(card, "META DE ECONOMIA (R$)", 18, 126, 234, 18, true, 8F, true);
            savingsGoalBox.SetBounds(18, 147, 234, 34);
            card.Controls.Add(savingsGoalBox);
            Button calculate = FinanceUi.CreateButton("Atualizar orçamento", Color.FromArgb(170, 112, 53));
            calculate.SetBounds(18, 205, 234, 42);
            calculate.Click += delegate { SaveBudgetAndRefresh(); };
            card.Controls.Add(calculate);
            FinanceUi.AddLabel(card, "O gasto planejado é sua renda menos a meta de economia. Os gastos reais vêm da aba Gastos e podem ser organizados por categoria.", 18, 270, 234, 110, false, 8.5F, false);

            Panel plannedCard = FinanceUi.CreateMetricCard(292, 0, 188, 92, "LIMITE DE GASTOS", out plannedSpendLabel);
            Panel actualCard = FinanceUi.CreateMetricCard(498, 0, 188, 92, "GASTO REAL", out actualSpendLabel);
            Panel balanceCard = FinanceUi.CreateMetricCard(704, 0, 188, 92, "AINDA DISPONÍVEL", out budgetBalanceLabel);
            page.Controls.Add(plannedCard);
            page.Controls.Add(actualCard);
            page.Controls.Add(balanceCard);
            FinanceUi.AddLabel(page, "GASTOS POR CATEGORIA", 292, 108, 400, 22, true, 9F, true);
            categoryGrid.SetBounds(292, 136, 600, 345);
            page.Controls.Add(categoryGrid);
            budgetStatusLabel.SetBounds(292, 493, 600, 52);
            budgetStatusLabel.ForeColor = FinanceUi.Muted;
            budgetStatusLabel.Font = new Font("Segoe UI", 9F);
            page.Controls.Add(budgetStatusLabel);
            incomeBox.TextChanged += delegate { RefreshBudgetView(); };
            savingsGoalBox.TextChanged += delegate { RefreshBudgetView(); };
        }

        private void BuildLoanPage()
        {
            Panel page = pages[2];
            Panel card = CreateCard(0, 0, 270, 500);
            page.Controls.Add(card);
            FinanceUi.AddLabel(card, "NOVA PROPOSTA", 18, 17, 230, 20, true, 9F, true);
            FinanceUi.AddLabel(card, "BANCO OU APELIDO", 18, 53, 234, 18, true, 8F, true);
            offerNameBox.SetBounds(18, 73, 234, 32);
            card.Controls.Add(offerNameBox);
            FinanceUi.AddLabel(card, "VALOR FINANCIADO (R$)", 18, 116, 234, 18, true, 8F, true);
            loanAmountBox.SetBounds(18, 136, 234, 32);
            card.Controls.Add(loanAmountBox);
            FinanceUi.AddLabel(card, "JUROS AO MÊS (%)", 18, 179, 234, 18, true, 8F, true);
            loanRateBox.SetBounds(18, 199, 234, 32);
            card.Controls.Add(loanRateBox);
            FinanceUi.AddLabel(card, "PRAZO (MESES)", 18, 242, 234, 18, true, 8F, true);
            loanMonthsBox.SetBounds(18, 262, 234, 32);
            card.Controls.Add(loanMonthsBox);
            FinanceUi.AddLabel(card, "SISTEMA", 18, 305, 234, 18, true, 8F, true);
            loanMethodBox.SetBounds(18, 325, 234, 32);
            card.Controls.Add(loanMethodBox);
            Button addButton = FinanceUi.CreateButton("Adicionar à comparação", Color.FromArgb(170, 112, 53));
            addButton.SetBounds(18, 378, 234, 42);
            addButton.Click += delegate { AddLoanOffer(); };
            card.Controls.Add(addButton);
            Button clearButton = FinanceUi.CreateButton("Limpar propostas", FinanceUi.Raised);
            clearButton.SetBounds(18, 432, 234, 38);
            clearButton.Click += delegate { loanOffers.Clear(); RefreshLoanGrid(); };
            card.Controls.Add(clearButton);

            FinanceUi.AddLabel(page, "COMPARE PARCELAS E CUSTO TOTAL", 292, 4, 580, 22, true, 9F, true);
            loanGrid.SetBounds(292, 32, 600, 248);
            page.Controls.Add(loanGrid);
            FinanceUi.AddLabel(page, "COMPARAÇÃO DO CUSTO TOTAL", 292, 292, 500, 20, true, 8.5F, true);
            loanChart.SetBounds(292, 316, 600, 218);
            loanChart.BackColor = FinanceUi.Card;
            page.Controls.Add(loanChart);
            loanStatusLabel.SetBounds(292, 544, 600, 34);
            loanStatusLabel.ForeColor = FinanceUi.Muted;
            loanStatusLabel.Font = new Font("Segoe UI", 9F);
            page.Controls.Add(loanStatusLabel);
            RefreshLoanGrid();
        }

        private void BuildInvestmentPage()
        {
            Panel page = pages[3];
            Panel card = CreateCard(0, 0, 270, 500);
            page.Controls.Add(card);
            FinanceUi.AddLabel(card, "SIMULE SUA CARTEIRA", 18, 17, 230, 20, true, 9F, true);
            AddLabeledInput(card, "SALDO INICIAL (R$)", investmentStartBox, 54);
            AddLabeledInput(card, "APORTE MENSAL (R$)", investmentMonthlyBox, 120);
            AddLabeledInput(card, "RENDIMENTO AO MÊS (%)", investmentRateBox, 186);
            AddLabeledInput(card, "PRAZO (ANOS)", investmentYearsBox, 252);
            Button calculate = FinanceUi.CreateButton("Gerar gráfico", Color.FromArgb(170, 112, 53));
            calculate.SetBounds(18, 318, 234, 42);
            calculate.Click += delegate { CalculateInvestment(); };
            card.Controls.Add(calculate);
            FinanceUi.AddLabel(card, "Estimativa matemática. Aportes no fim de cada mês; taxas e resultados reais podem variar.", 18, 382, 234, 70, false, 8.5F, false);
            investmentSummaryLabel.SetBounds(292, 0, 600, 58);
            investmentSummaryLabel.ForeColor = FinanceUi.Text;
            investmentSummaryLabel.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            page.Controls.Add(investmentSummaryLabel);
            projectionChart.SetBounds(292, 66, 600, 440);
            projectionChart.BackColor = FinanceUi.Card;
            page.Controls.Add(projectionChart);
        }

        private void BuildExportPage()
        {
            Panel page = pages[4];
            Panel card = CreateCard(0, 0, 300, 280);
            page.Controls.Add(card);
            FinanceUi.AddLabel(card, "ESCOLHA UM RELATÓRIO", 18, 18, 260, 20, true, 9F, true);
            reportBox.SetBounds(18, 54, 264, 36);
            card.Controls.Add(reportBox);
            Button csv = FinanceUi.CreateButton("Salvar como CSV", Color.FromArgb(48, 71, 76));
            csv.SetBounds(18, 111, 264, 40);
            csv.Click += delegate { ExportCsv(); };
            card.Controls.Add(csv);
            Button pdf = FinanceUi.CreateButton("Salvar como PDF", Color.FromArgb(170, 112, 53));
            pdf.SetBounds(18, 163, 264, 40);
            pdf.Click += delegate { ExportPdf(); };
            card.Controls.Add(pdf);
            exportStatusLabel.SetBounds(18, 218, 264, 44);
            exportStatusLabel.ForeColor = FinanceUi.Muted;
            exportStatusLabel.Font = new Font("Segoe UI", 8.5F);
            card.Controls.Add(exportStatusLabel);
            FinanceUi.AddLabel(page, "PRÉVIA DO ARQUIVO", 322, 4, 400, 22, true, 9F, true);
            reportPreview.SetBounds(322, 32, 570, 500);
            reportPreview.BackColor = FinanceUi.Card;
            reportPreview.ForeColor = FinanceUi.Text;
            reportPreview.BorderStyle = BorderStyle.None;
            reportPreview.Font = new Font("Consolas", 8.5F);
            reportPreview.HorizontalScrollbar = true;
            page.Controls.Add(reportPreview);
            reportBox.SelectedIndexChanged += delegate { RefreshReportPreview(); };
        }

        private static Panel CreateCard(int x, int y, int width, int height)
        {
            Panel card = new RoundedPanel();
            card.SetBounds(x, y, width, height);
            card.BackColor = FinanceUi.Card;
            return card;
        }

        private static void AddLabeledInput(Control parent, string labelText, TextBox box, int top)
        {
            FinanceUi.AddLabel(parent, labelText, 18, top, 234, 18, true, 8F, true);
            box.SetBounds(18, top + 20, 234, 32);
            parent.Controls.Add(box);
        }

        private void ShowToolPage(int index)
        {
            if (index < 0 || index >= pages.Length) return;
            selectedPage = index;
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].Visible = i == index;
                navigationButtons[i].BackColor = i == index ? Color.FromArgb(170, 112, 53) : FinanceUi.Raised;
            }
            pages[index].BringToFront();
            globalStatusLabel.BringToFront();
            if (index == 0) RefreshExpenseGrid();
            if (index == 1) RefreshBudgetView();
            if (index == 4) RefreshReportPreview();
        }

        private void LoadData()
        {
            try
            {
                if (!Directory.Exists(dataDirectory)) Directory.CreateDirectory(dataDirectory);
                if (File.Exists(expensesPath))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(List<ExpenseEntry>));
                    using (FileStream stream = File.OpenRead(expensesPath))
                    {
                        List<ExpenseEntry> loaded = serializer.ReadObject(stream) as List<ExpenseEntry>;
                        if (loaded != null) expenses.AddRange(loaded);
                    }
                }
                if (File.Exists(budgetPath))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(BudgetSettings));
                    using (FileStream stream = File.OpenRead(budgetPath))
                    {
                        BudgetSettings loaded = serializer.ReadObject(stream) as BudgetSettings;
                        if (loaded != null) budgetSettings = loaded;
                    }
                }
            }
            catch
            {
                if (globalStatusLabel != null) globalStatusLabel.Text = "Não foi possível ler alguns dados financeiros salvos. Os novos lançamentos continuarão disponíveis.";
            }
        }

        private void SaveExpenses()
        {
            try
            {
                Directory.CreateDirectory(dataDirectory);
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(List<ExpenseEntry>));
                using (FileStream stream = File.Create(expensesPath)) serializer.WriteObject(stream, expenses);
                globalStatusLabel.Text = "Lançamentos salvos neste computador.";
            }
            catch (Exception ex) { globalStatusLabel.Text = "Não foi possível salvar os lançamentos: " + ex.Message; }
        }

        private void AddExpense()
        {
            double amount;
            string description = (descriptionBox.Text ?? "").Trim();
            if (description.Length == 0)
            {
                MessageBox.Show(this, "Digite uma descrição para o gasto.", "Novo gasto", MessageBoxButtons.OK, MessageBoxIcon.Information);
                descriptionBox.Focus();
                return;
            }
            if (!FinanceUi.TryParseNumber(expenseAmountBox.Text, out amount) || amount <= 0)
            {
                MessageBox.Show(this, "Informe um valor maior que zero.", "Novo gasto", MessageBoxButtons.OK, MessageBoxIcon.Information);
                expenseAmountBox.Focus();
                return;
            }
            expenses.Add(new ExpenseEntry { Id = Guid.NewGuid().ToString("N"), Description = description, Category = Convert.ToString(categoryBox.SelectedItem), Amount = amount, Date = expenseDateBox.Value.Date });
            SaveExpenses();
            descriptionBox.Clear();
            expenseAmountBox.Text = "0,00";
            RefreshExpenseGrid();
            RefreshBudgetView();
            RefreshReportPreview();
            descriptionBox.Focus();
        }

        private void RemoveSelectedExpense()
        {
            if (expensesGrid.SelectedRows.Count == 0) return;
            string id = Convert.ToString(expensesGrid.SelectedRows[0].Tag);
            expenses.RemoveAll(delegate(ExpenseEntry item) { return item.Id == id; });
            SaveExpenses();
            RefreshExpenseGrid();
            RefreshBudgetView();
            RefreshReportPreview();
        }

        private bool IsInSelectedMonth(ExpenseEntry entry)
        {
            return entry.Date.Year == monthPicker.Value.Year && entry.Date.Month == monthPicker.Value.Month;
        }

        private double GetMonthlyExpenses()
        {
            double total = 0;
            foreach (ExpenseEntry entry in expenses) if (IsInSelectedMonth(entry)) total += entry.Amount;
            return total;
        }

        private void RefreshExpenseGrid()
        {
            if (expensesGrid == null || monthPicker == null || expenseTotalLabel == null) return;
            expensesGrid.Rows.Clear();
            double total = 0;
            int count = 0;
            for (int i = expenses.Count - 1; i >= 0; i--)
            {
                ExpenseEntry entry = expenses[i];
                if (!IsInSelectedMonth(entry)) continue;
                int row = expensesGrid.Rows.Add(entry.Date.ToString("dd/MM/yyyy", FinanceUi.Brazilian), entry.Category, entry.Description, FinanceUi.FormatMoney(entry.Amount));
                expensesGrid.Rows[row].Tag = entry.Id;
                expensesGrid.Rows[row].Cells[0].Style.ForeColor = FinanceUi.Gold;
                total += entry.Amount;
                count++;
            }
            expenseTotalLabel.Text = FinanceUi.FormatMoney(total);
            expenseCountLabel.Text = count.ToString(FinanceUi.Brazilian) + (count == 1 ? " lançamento no período" : " lançamentos no período");
        }

        private void SaveBudgetAndRefresh()
        {
            double income;
            double savings;
            if (!FinanceUi.TryParseNumber(incomeBox.Text, out income) || income < 0 || !FinanceUi.TryParseNumber(savingsGoalBox.Text, out savings) || savings < 0 || savings > income)
            {
                MessageBox.Show(this, "Confira os valores. A renda e a meta devem ser positivas, e a meta de economia não pode ser maior que a renda.", "Orçamento", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            budgetSettings = new BudgetSettings { MonthlyIncome = income, MonthlySavingsGoal = savings };
            try
            {
                Directory.CreateDirectory(dataDirectory);
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(BudgetSettings));
                using (FileStream stream = File.Create(budgetPath)) serializer.WriteObject(stream, budgetSettings);
                globalStatusLabel.Text = "Orçamento salvo neste computador.";
            }
            catch (Exception ex) { globalStatusLabel.Text = "Não foi possível salvar o orçamento: " + ex.Message; }
            RefreshBudgetView();
            RefreshReportPreview();
        }

        private void RefreshBudgetView()
        {
            if (categoryGrid == null || incomeBox == null || monthPicker == null) return;
            double income;
            double savings;
            if (!FinanceUi.TryParseNumber(incomeBox.Text, out income)) income = budgetSettings.MonthlyIncome;
            if (!FinanceUi.TryParseNumber(savingsGoalBox.Text, out savings)) savings = budgetSettings.MonthlySavingsGoal;
            double planned = Math.Max(0, income - savings);
            double actual = GetMonthlyExpenses();
            plannedSpendLabel.Text = FinanceUi.FormatMoney(planned);
            actualSpendLabel.Text = FinanceUi.FormatMoney(actual);
            double remaining = planned - actual;
            budgetBalanceLabel.Text = FinanceUi.FormatMoney(remaining);
            budgetBalanceLabel.ForeColor = remaining >= 0 ? FinanceUi.Text : Color.FromArgb(237, 133, 114);
            categoryGrid.Rows.Clear();
            double total = actual;
            foreach (string category in Categories)
            {
                double amount = 0;
                foreach (ExpenseEntry entry in expenses)
                    if (IsInSelectedMonth(entry) && String.Equals(entry.Category, category, StringComparison.OrdinalIgnoreCase)) amount += entry.Amount;
                if (amount <= 0 && total > 0) continue;
                double percent = total > 0 ? amount / total * 100.0 : 0;
                categoryGrid.Rows.Add(category, FinanceUi.FormatMoney(amount), percent.ToString("0.0", FinanceUi.Brazilian) + "%");
            }
            if (remaining < 0)
                budgetStatusLabel.Text = "Você passou do limite planejado em " + FinanceUi.FormatMoney(Math.Abs(remaining)) + ". Revise os lançamentos ou o orçamento.";
            else if (income <= 0)
                budgetStatusLabel.Text = "Informe sua renda e a meta de economia e depois salve o orçamento.";
            else
                budgetStatusLabel.Text = "Depois dos gastos registrados, restam " + FinanceUi.FormatMoney(remaining) + " do limite mensal planejado.";
        }

        private void AddLoanOffer()
        {
            if (loanOffers.Count >= 8)
            {
                MessageBox.Show(this, "O limite é de 8 propostas para manter a comparação fácil de ler.", "Comparar empréstimos", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            double principal;
            double ratePercent;
            int months;
            if (!FinanceUi.TryParseNumber(loanAmountBox.Text, out principal) || principal <= 0 || principal > 1000000000000.0 ||
                !FinanceUi.TryParseNumber(loanRateBox.Text, out ratePercent) || ratePercent < 0 || ratePercent > 100 ||
                !Int32.TryParse(loanMonthsBox.Text.Trim(), NumberStyles.Integer, FinanceUi.Brazilian, out months) || months < 1 || months > 600)
            {
                MessageBox.Show(this, "Confira o valor, a taxa mensal e o prazo (de 1 a 600 meses).", "Comparar empréstimos", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string name = (offerNameBox.Text ?? "").Trim();
            if (name.Length == 0) name = "Proposta " + (loanOffers.Count + 1).ToString(FinanceUi.Brazilian);
            double rate = ratePercent / 100.0;
            bool sac = loanMethodBox.SelectedIndex == 1;
            double fixedInstallment = rate == 0 ? principal / months : principal * rate / (1.0 - Math.Pow(1.0 + rate, -months));
            double balance = principal;
            double first = 0;
            double interestTotal = 0;
            double paidTotal = 0;
            double amortizationFixed = principal / months;
            for (int month = 1; month <= months; month++)
            {
                double interest = balance * rate;
                double amortization = sac ? amortizationFixed : fixedInstallment - interest;
                double installment = sac ? amortization + interest : fixedInstallment;
                if (month == months) { amortization = balance; installment = amortization + interest; }
                if (month == 1) first = installment;
                interestTotal += interest;
                paidTotal += installment;
                balance = Math.Max(0, balance - amortization);
            }
            loanOffers.Add(new LoanOffer { Name = name, Method = sac ? "SAC" : "Price", FirstInstallment = first, Interest = interestTotal, TotalPaid = paidTotal });
            offerNameBox.Clear();
            RefreshLoanGrid();
            RefreshReportPreview();
        }

        private void RefreshLoanGrid()
        {
            if (loanGrid == null) return;
            loanGrid.Rows.Clear();
            double cheapest = Double.MaxValue;
            foreach (LoanOffer offer in loanOffers) if (offer.TotalPaid < cheapest) cheapest = offer.TotalPaid;
            foreach (LoanOffer offer in loanOffers)
            {
                int row = loanGrid.Rows.Add(offer.Name, offer.Method, FinanceUi.FormatMoney(offer.FirstInstallment), FinanceUi.FormatMoney(offer.Interest), FinanceUi.FormatMoney(offer.TotalPaid));
                if (Math.Abs(offer.TotalPaid - cheapest) < 0.005) loanGrid.Rows[row].DefaultCellStyle.ForeColor = Color.FromArgb(155, 219, 166);
            }
            loanChart.SetOffers(loanOffers);
            if (loanOffers.Count == 0) loanStatusLabel.Text = "Adicione propostas com o mesmo valor financiado para comparar os custos.";
            else if (loanOffers.Count == 1) loanStatusLabel.Text = "Adicione outra proposta para descobrir qual tem o menor custo total.";
            else loanStatusLabel.Text = "A proposta em verde tem o menor total pago. Confira também prazo e valor da parcela.";
        }

        private void CalculateInvestment()
        {
            double initial;
            double monthly;
            double ratePercent;
            int years;
            if (!FinanceUi.TryParseNumber(investmentStartBox.Text, out initial) || initial < 0 ||
                !FinanceUi.TryParseNumber(investmentMonthlyBox.Text, out monthly) || monthly < 0 ||
                !FinanceUi.TryParseNumber(investmentRateBox.Text, out ratePercent) || ratePercent < -100 || ratePercent > 100 ||
                !Int32.TryParse(investmentYearsBox.Text.Trim(), NumberStyles.Integer, FinanceUi.Brazilian, out years) || years < 1 || years > 50)
            {
                investmentSummaryLabel.Text = "Confira os valores e informe um prazo entre 1 e 50 anos.";
                investmentBalances.Clear(); investmentContributions.Clear(); projectionChart.SetData(investmentBalances, investmentContributions);
                return;
            }
            int months = years * 12;
            double rate = ratePercent / 100.0;
            double balance = initial;
            double contributed = initial;
            investmentBalances.Clear();
            investmentContributions.Clear();
            investmentBalances.Add(balance);
            investmentContributions.Add(contributed);
            for (int month = 1; month <= months; month++)
            {
                balance = balance * (1.0 + rate) + monthly;
                contributed += monthly;
                if (Double.IsNaN(balance) || Double.IsInfinity(balance))
                {
                    investmentSummaryLabel.Text = "O valor projetado ficou grande demais. Reduza a taxa ou o prazo.";
                    investmentBalances.Clear(); investmentContributions.Clear(); projectionChart.SetData(investmentBalances, investmentContributions);
                    return;
                }
                investmentBalances.Add(balance);
                investmentContributions.Add(contributed);
            }
            double interest = balance - contributed;
            investmentSummaryLabel.Text = "Saldo estimado: " + FinanceUi.FormatMoney(balance) + "   ·   Aportes: " + FinanceUi.FormatMoney(contributed) + "   ·   Rendimentos: " + FinanceUi.FormatMoney(interest);
            projectionChart.SetData(investmentBalances, investmentContributions);
            RefreshReportPreview();
        }

        private string GetReportTitle()
        {
            switch (reportBox.SelectedIndex)
            {
                case 1: return "Orçamento do mês";
                case 2: return "Comparação de empréstimos";
                case 3: return "Projeção de investimentos";
                default: return "Gastos do mês";
            }
        }

        private List<string[]> BuildReportRows()
        {
            List<string[]> rows = new List<string[]>();
            string period = monthPicker.Value.ToString("MMMM yyyy", FinanceUi.Brazilian);
            rows.Add(new string[] { "Rún — " + GetReportTitle() });
            rows.Add(new string[] { "Período", period });
            if (reportBox.SelectedIndex == 1)
            {
                double income;
                double savings;
                if (!FinanceUi.TryParseNumber(incomeBox.Text, out income)) income = budgetSettings.MonthlyIncome;
                if (!FinanceUi.TryParseNumber(savingsGoalBox.Text, out savings)) savings = budgetSettings.MonthlySavingsGoal;
                double actual = GetMonthlyExpenses();
                rows.Add(new string[] { "Indicador", "Valor" });
                rows.Add(new string[] { "Renda líquida", FinanceUi.FormatMoney(income) });
                rows.Add(new string[] { "Meta de economia", FinanceUi.FormatMoney(savings) });
                rows.Add(new string[] { "Limite planejado de gastos", FinanceUi.FormatMoney(Math.Max(0, income - savings)) });
                rows.Add(new string[] { "Gastos registrados", FinanceUi.FormatMoney(actual) });
                rows.Add(new string[] { "Disponível no limite", FinanceUi.FormatMoney(income - savings - actual) });
                rows.Add(new string[] { "Categoria", "Total" });
                foreach (string category in Categories)
                {
                    double amount = 0;
                    foreach (ExpenseEntry entry in expenses) if (IsInSelectedMonth(entry) && entry.Category == category) amount += entry.Amount;
                    if (amount > 0) rows.Add(new string[] { category, FinanceUi.FormatMoney(amount) });
                }
            }
            else if (reportBox.SelectedIndex == 2)
            {
                rows.Add(new string[] { "Proposta", "Sistema", "1ª parcela", "Juros totais", "Total pago" });
                foreach (LoanOffer offer in loanOffers) rows.Add(new string[] { offer.Name, offer.Method, FinanceUi.FormatMoney(offer.FirstInstallment), FinanceUi.FormatMoney(offer.Interest), FinanceUi.FormatMoney(offer.TotalPaid) });
                if (loanOffers.Count == 0) rows.Add(new string[] { "Nenhuma proposta adicionada" });
            }
            else if (reportBox.SelectedIndex == 3)
            {
                rows.Add(new string[] { "Mês", "Total aportado", "Saldo estimado", "Rendimento" });
                for (int i = 0; i < investmentBalances.Count; i++)
                {
                    rows.Add(new string[] { i.ToString(FinanceUi.Brazilian), FinanceUi.FormatMoney(investmentContributions[i]), FinanceUi.FormatMoney(investmentBalances[i]), FinanceUi.FormatMoney(investmentBalances[i] - investmentContributions[i]) });
                }
                if (investmentBalances.Count == 0) rows.Add(new string[] { "Gere uma projeção na aba Investimentos" });
            }
            else
            {
                rows.Add(new string[] { "Data", "Categoria", "Descrição", "Valor" });
                double total = 0;
                foreach (ExpenseEntry entry in expenses)
                {
                    if (!IsInSelectedMonth(entry)) continue;
                    rows.Add(new string[] { entry.Date.ToString("dd/MM/yyyy", FinanceUi.Brazilian), entry.Category, entry.Description, FinanceUi.FormatMoney(entry.Amount) });
                    total += entry.Amount;
                }
                rows.Add(new string[] { "Total do mês", "", "", FinanceUi.FormatMoney(total) });
                if (rows.Count == 4) rows.Insert(3, new string[] { "Nenhum gasto registrado neste mês" });
            }
            return rows;
        }

        private void RefreshReportPreview()
        {
            if (reportPreview == null || reportBox == null || monthPicker == null) return;
            reportPreview.Items.Clear();
            List<string[]> rows = BuildReportRows();
            int count = 0;
            foreach (string[] row in rows)
            {
                reportPreview.Items.Add(String.Join("  |  ", row));
                count++;
                if (count >= 140) { reportPreview.Items.Add("… prévia limitada; o arquivo exportado incluirá o restante."); break; }
            }
        }

        private void ExportCsv()
        {
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Filter = "Planilha CSV (*.csv)|*.csv";
                dialog.FileName = "Runas_" + GetReportTitle().Replace(' ', '_') + "_" + monthPicker.Value.ToString("yyyy-MM", CultureInfo.InvariantCulture) + ".csv";
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                StringBuilder csv = new StringBuilder();
                foreach (string[] row in BuildReportRows())
                {
                    List<string> escaped = new List<string>();
                    foreach (string value in row) escaped.Add(CsvEscape(value));
                    csv.AppendLine(String.Join(";", escaped.ToArray()));
                }
                File.WriteAllText(dialog.FileName, csv.ToString(), new UTF8Encoding(true));
                exportStatusLabel.Text = "CSV salvo em " + dialog.FileName;
                globalStatusLabel.Text = "Relatório CSV exportado.";
            }
        }

        private void ExportPdf()
        {
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Filter = "Documento PDF (*.pdf)|*.pdf";
                dialog.FileName = "Runas_" + GetReportTitle().Replace(' ', '_') + "_" + monthPicker.Value.ToString("yyyy-MM", CultureInfo.InvariantCulture) + ".pdf";
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                byte[] pdf = CreatePdf(GetReportTitle(), BuildReportRows());
                File.WriteAllBytes(dialog.FileName, pdf);
                exportStatusLabel.Text = "PDF salvo em " + dialog.FileName;
                globalStatusLabel.Text = "Relatório PDF exportado.";
            }
        }

        private static string CsvEscape(string value)
        {
            string text = value ?? "";
            if (text.IndexOf(';') >= 0 || text.IndexOf('"') >= 0 || text.IndexOf('\r') >= 0 || text.IndexOf('\n') >= 0)
                return "\"" + text.Replace("\"", "\"\"") + "\"";
            return text;
        }

        private static byte[] CreatePdf(string title, List<string[]> rows)
        {
            const int linesPerPage = 45;
            int pageCount = Math.Max(1, (int)Math.Ceiling(rows.Count / (double)linesPerPage));
            int fontObject = 3 + pageCount * 2;
            Dictionary<int, string> objects = new Dictionary<int, string>();
            objects[1] = "<< /Type /Catalog /Pages 2 0 R >>";
            StringBuilder kids = new StringBuilder();
            for (int i = 0; i < pageCount; i++) kids.Append((3 + i * 2).ToString(CultureInfo.InvariantCulture)).Append(" 0 R ");
            objects[2] = "<< /Type /Pages /Kids [" + kids.ToString() + "] /Count " + pageCount.ToString(CultureInfo.InvariantCulture) + " >>";
            for (int page = 0; page < pageCount; page++)
            {
                int pageObject = 3 + page * 2;
                int contentObject = pageObject + 1;
                int start = page * linesPerPage;
                int end = Math.Min(rows.Count, start + linesPerPage);
                StringBuilder content = new StringBuilder();
                content.Append("0.78 0.51 0.26 rg 48 770 499 2 re f\n");
                content.Append("BT /F1 17 Tf 48 792 Td <").Append(PdfHex("Rún — " + title)).Append("> Tj ET\n");
                content.Append("BT /F1 9 Tf 48 748 Td <").Append(PdfHex("Gerado em " + DateTime.Now.ToString("dd/MM/yyyy HH:mm", FinanceUi.Brazilian))).Append("> Tj ET\n");
                int y = 724;
                for (int row = start; row < end; row++)
                {
                    string line = String.Join("  |  ", rows[row]);
                    if (line.Length > 100) line = line.Substring(0, 97) + "...";
                    content.Append("BT /F1 9 Tf 48 ").Append(y.ToString(CultureInfo.InvariantCulture)).Append(" Td <").Append(PdfHex(line)).Append("> Tj ET\n");
                    y -= 15;
                }
                if (pageCount > 1)
                {
                    string footer = "Página " + (page + 1).ToString(FinanceUi.Brazilian) + " de " + pageCount.ToString(FinanceUi.Brazilian);
                    content.Append("BT /F1 8 Tf 475 28 Td <").Append(PdfHex(footer)).Append("> Tj ET\n");
                }
                string stream = content.ToString();
                objects[pageObject] = "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 " + fontObject.ToString(CultureInfo.InvariantCulture) + " 0 R >> >> /Contents " + contentObject.ToString(CultureInfo.InvariantCulture) + " 0 R >>";
                objects[contentObject] = "<< /Length " + Encoding.ASCII.GetByteCount(stream).ToString(CultureInfo.InvariantCulture) + " >>\nstream\n" + stream + "endstream";
            }
            objects[fontObject] = "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>";
            StringBuilder pdf = new StringBuilder();
            pdf.Append("%PDF-1.4\n");
            long[] offsets = new long[fontObject + 1];
            for (int id = 1; id <= fontObject; id++)
            {
                offsets[id] = Encoding.ASCII.GetByteCount(pdf.ToString());
                pdf.Append(id.ToString(CultureInfo.InvariantCulture)).Append(" 0 obj\n").Append(objects[id]).Append("\nendobj\n");
            }
            long xref = Encoding.ASCII.GetByteCount(pdf.ToString());
            pdf.Append("xref\n0 ").Append((fontObject + 1).ToString(CultureInfo.InvariantCulture)).Append("\n0000000000 65535 f \n");
            for (int id = 1; id <= fontObject; id++) pdf.Append(offsets[id].ToString("D10", CultureInfo.InvariantCulture)).Append(" 00000 n \n");
            pdf.Append("trailer\n<< /Size ").Append((fontObject + 1).ToString(CultureInfo.InvariantCulture)).Append(" /Root 1 0 R >>\nstartxref\n").Append(xref.ToString(CultureInfo.InvariantCulture)).Append("\n%%EOF");
            return Encoding.ASCII.GetBytes(pdf.ToString());
        }

        private static string PdfHex(string value)
        {
            byte[] bytes = Encoding.GetEncoding(1252).GetBytes(value ?? "");
            StringBuilder hex = new StringBuilder(bytes.Length * 2);
            foreach (byte b in bytes) hex.Append(b.ToString("X2", CultureInfo.InvariantCulture));
            return hex.ToString();
        }
    }

    internal sealed class LoanOffer
    {
        public string Name;
        public string Method;
        public double FirstInstallment;
        public double Interest;
        public double TotalPaid;
    }

    internal sealed class ProjectionChart : Control
    {
        private readonly List<double> balances = new List<double>();
        private readonly List<double> contributions = new List<double>();
        private int hoverIndex = -1;

        public ProjectionChart()
        {
            DoubleBuffered = true;
            BackColor = FinanceUi.Card;
            ResizeRedraw = true;
            Cursor = Cursors.Cross;
            MouseMove += UpdateHover;
            MouseLeave += delegate { if (hoverIndex >= 0) { hoverIndex = -1; Invalidate(); } };
        }

        public void SetData(List<double> newBalances, List<double> newContributions)
        {
            balances.Clear();
            contributions.Clear();
            if (newBalances != null) balances.AddRange(newBalances);
            if (newContributions != null) contributions.AddRange(newContributions);
            hoverIndex = -1;
            Invalidate();
        }

        private void UpdateHover(object sender, MouseEventArgs e)
        {
            if (balances.Count < 2) return;
            int left = 72;
            int right = Math.Max(left + 10, Width - 20);
            if (e.X < left || e.X > right)
            {
                if (hoverIndex >= 0) { hoverIndex = -1; Invalidate(); }
                return;
            }
            int next = (int)Math.Round((e.X - left) / (double)(right - left) * (balances.Count - 1));
            next = Math.Max(0, Math.Min(balances.Count - 1, next));
            if (next != hoverIndex) { hoverIndex = next; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            Rectangle plot = new Rectangle(76, 65, Math.Max(20, Width - 100), Math.Max(20, Height - 132));
            using (Pen grid = new Pen(Color.FromArgb(47, 65, 70), 1F))
            using (Pen axis = new Pen(Color.FromArgb(91, 112, 116), 1F))
            using (Pen balancePen = new Pen(Color.FromArgb(235, 180, 101), 3F))
            using (Pen contributionPen = new Pen(Color.FromArgb(99, 177, 169), 2F))
            using (Pen crosshairPen = new Pen(Color.FromArgb(145, 167, 165), 1F))
            using (Font titleFont = new Font("Segoe UI", 9F, FontStyle.Bold))
            using (Font labelFont = new Font("Segoe UI", 8F))
            using (Font smallFont = new Font("Segoe UI", 7.5F))
            using (Brush textBrush = new SolidBrush(FinanceUi.Muted))
            using (Brush titleBrush = new SolidBrush(FinanceUi.Text))
            using (Brush goldBrush = new SolidBrush(Color.FromArgb(235, 180, 101)))
            using (Brush tealBrush = new SolidBrush(Color.FromArgb(99, 177, 169)))
            {
                g.DrawString("EVOLUÇÃO DO PATRIMÔNIO", titleFont, titleBrush, 18, 16);
                g.DrawString("Passe o cursor no gráfico para ver cada mês", smallFont, textBrush, 18, 36);
                if (balances.Count < 2)
                {
                    g.DrawString("Informe os valores e gere uma projeção para ver a evolução.", labelFont, textBrush, plot.Left + 12, plot.Top + 28);
                    return;
                }

                double dataMaximum = 0;
                foreach (double value in balances) if (value > dataMaximum) dataMaximum = value;
                double maximum = NiceMaximum(dataMaximum);
                for (int i = 0; i <= 4; i++)
                {
                    double value = maximum * (4 - i) / 4.0;
                    int y = plot.Top + i * plot.Height / 4;
                    g.DrawLine(grid, plot.Left, y, plot.Right, y);
                    string label = CompactMoney(value);
                    SizeF labelSize = g.MeasureString(label, smallFont);
                    g.DrawString(label, smallFont, textBrush, Math.Max(2, plot.Left - labelSize.Width - 8), y - labelSize.Height / 2);
                }
                g.DrawLine(axis, plot.Left, plot.Top, plot.Left, plot.Bottom);
                g.DrawLine(axis, plot.Left, plot.Bottom, plot.Right, plot.Bottom);
                DrawArea(g, balances, maximum, plot);
                PointF[] balancePoints = GetPoints(balances, maximum, plot);
                PointF[] contributionPoints = GetPoints(contributions, maximum, plot);
                if (balancePoints.Length > 1) g.DrawLines(balancePen, balancePoints);
                if (contributionPoints.Length > 1) g.DrawLines(contributionPen, contributionPoints);

                int months = balances.Count - 1;
                for (int i = 0; i <= 4; i++)
                {
                    int month = (int)Math.Round(months * i / 4.0);
                    float x = plot.Left + (float)i * plot.Width / 4.0f;
                    g.DrawLine(grid, x, plot.Bottom, x, plot.Bottom + 4);
                    string period = months >= 24
                        ? (month / 12.0).ToString("0.#", FinanceUi.Brazilian) + " a"
                        : month.ToString(FinanceUi.Brazilian) + " m";
                    SizeF periodSize = g.MeasureString(period, smallFont);
                    g.DrawString(period, smallFont, textBrush, x - periodSize.Width / 2, plot.Bottom + 8);
                }

                float legendY = Height - 28;
                g.DrawLine(balancePen, 20, legendY + 5, 40, legendY + 5);
                g.DrawString("SALDO PROJETADO", smallFont, goldBrush, 46, legendY - 2);
                g.DrawLine(contributionPen, 190, legendY + 5, 210, legendY + 5);
                g.DrawString("TOTAL APORTADO", smallFont, tealBrush, 216, legendY - 2);

                if (hoverIndex >= 0 && hoverIndex < balancePoints.Length)
                {
                    PointF point = balancePoints[hoverIndex];
                    g.DrawLine(crosshairPen, point.X, plot.Top, point.X, plot.Bottom);
                    using (Brush dotFill = new SolidBrush(Color.FromArgb(255, 232, 199)))
                    using (Pen dotOutline = new Pen(Color.FromArgb(13, 22, 30), 2F))
                    {
                        g.FillEllipse(dotFill, point.X - 5, point.Y - 5, 10, 10);
                        g.DrawEllipse(dotOutline, point.X - 5, point.Y - 5, 10, 10);
                    }
                    DrawTooltip(g, point, hoverIndex, months, plot, titleFont, smallFont, titleBrush, textBrush, goldBrush);
                }
            }
        }

        private static void DrawArea(Graphics g, List<double> values, double maximum, Rectangle plot)
        {
            if (values == null || values.Count < 2) return;
            PointF[] points = GetPoints(values, maximum, plot);
            using (GraphicsPath area = new GraphicsPath())
            using (LinearGradientBrush fill = new LinearGradientBrush(plot, Color.FromArgb(105, 220, 166, 91), Color.FromArgb(3, 220, 166, 91), LinearGradientMode.Vertical))
            {
                area.AddLines(points);
                area.AddLine(points[points.Length - 1].X, points[points.Length - 1].Y, plot.Right, plot.Bottom);
                area.AddLine(plot.Right, plot.Bottom, plot.Left, plot.Bottom);
                area.CloseFigure();
                g.FillPath(fill, area);
            }
        }

        private static PointF[] GetPoints(List<double> values, double maximum, Rectangle plot)
        {
            if (values == null || values.Count < 2) return new PointF[0];
            PointF[] points = new PointF[values.Count];
            for (int i = 0; i < values.Count; i++)
            {
                float x = plot.Left + (float)i / (values.Count - 1) * plot.Width;
                float y = plot.Bottom - (float)(values[i] / Math.Max(1, maximum)) * plot.Height;
                points[i] = new PointF(x, y);
            }
            return points;
        }

        private static double NiceMaximum(double value)
        {
            if (value <= 0 || Double.IsNaN(value) || Double.IsInfinity(value)) return 1;
            double magnitude = Math.Pow(10, Math.Floor(Math.Log10(value)));
            double normalized = value / magnitude;
            double nice = normalized <= 1 ? 1 : normalized <= 2 ? 2 : normalized <= 5 ? 5 : 10;
            return nice * magnitude;
        }

        private static string CompactMoney(double value)
        {
            if (value >= 1000000000) return "R$ " + (value / 1000000000).ToString("0.#", FinanceUi.Brazilian) + " bi";
            if (value >= 1000000) return "R$ " + (value / 1000000).ToString("0.#", FinanceUi.Brazilian) + " mi";
            if (value >= 10000) return "R$ " + (value / 1000).ToString("0.#", FinanceUi.Brazilian) + " mil";
            return "R$ " + value.ToString("N0", FinanceUi.Brazilian);
        }

        private void DrawTooltip(Graphics g, PointF point, int index, int totalMonths, Rectangle plot, Font titleFont, Font smallFont, Brush titleBrush, Brush mutedBrush, Brush valueBrush)
        {
            double contributed = index < contributions.Count ? contributions[index] : 0;
            double earnings = balances[index] - contributed;
            string period = totalMonths >= 24 ? (index / 12.0).ToString("0.#", FinanceUi.Brazilian) + " anos" : index.ToString(FinanceUi.Brazilian) + " meses";
            Rectangle box = new Rectangle(0, 0, 204, 78);
            box.X = point.X + 14 + box.Width > plot.Right ? (int)point.X - box.Width - 14 : (int)point.X + 14;
            box.Y = Math.Max(plot.Top + 4, Math.Min(plot.Bottom - box.Height - 4, (int)point.Y - box.Height - 6));
            using (GraphicsPath path = RoundedBox(box, 9))
            using (Brush background = new SolidBrush(Color.FromArgb(248, 20, 34, 42)))
            using (Pen border = new Pen(Color.FromArgb(111, 138, 139), 1F))
            {
                g.FillPath(background, path);
                g.DrawPath(border, path);
            }
            g.DrawString(period + "  ·  mês " + index.ToString(FinanceUi.Brazilian), smallFont, mutedBrush, box.Left + 10, box.Top + 7);
            g.DrawString(FinanceUi.FormatMoney(balances[index]), titleFont, titleBrush, box.Left + 10, box.Top + 22);
            g.DrawString("Aportes " + FinanceUi.FormatMoney(contributed), smallFont, mutedBrush, box.Left + 10, box.Top + 48);
            g.DrawString("Rend. " + FinanceUi.FormatMoney(earnings), smallFont, valueBrush, box.Left + 10, box.Top + 62);
        }

        private static GraphicsPath RoundedBox(Rectangle rectangle, int radius)
        {
            int diameter = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(rectangle.Left, rectangle.Top, diameter, diameter, 180, 90);
            path.AddArc(rectangle.Right - diameter, rectangle.Top, diameter, diameter, 270, 90);
            path.AddArc(rectangle.Right - diameter, rectangle.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rectangle.Left, rectangle.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal sealed class LoanComparisonChart : Control
    {
        private readonly List<LoanOffer> offers = new List<LoanOffer>();

        public LoanComparisonChart()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = FinanceUi.Card;
        }

        public void SetOffers(List<LoanOffer> newOffers)
        {
            offers.Clear();
            if (newOffers != null) offers.AddRange(newOffers);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            using (Font labelFont = new Font("Segoe UI", 8F))
            using (Font smallFont = new Font("Segoe UI", 7.5F))
            using (Brush muted = new SolidBrush(FinanceUi.Muted))
            using (Brush text = new SolidBrush(FinanceUi.Text))
            using (Brush gold = new SolidBrush(FinanceUi.Gold))
            using (Pen grid = new Pen(Color.FromArgb(50, 67, 72), 1F))
            {
                if (offers.Count == 0)
                {
                    g.DrawString("Adicione propostas para visualizar os custos lado a lado.", labelFont, muted, 20, 24);
                    return;
                }
                double maximum = 1;
                double minimum = Double.MaxValue;
                foreach (LoanOffer offer in offers)
                {
                    if (offer.TotalPaid > maximum) maximum = offer.TotalPaid;
                    if (offer.TotalPaid < minimum) minimum = offer.TotalPaid;
                }
                int plotLeft = 155;
                int plotRight = Math.Max(plotLeft + 60, Width - 145);
                int plotTop = 30;
                int plotBottom = Height - 12;
                g.DrawString("CUSTO RELATIVO AO TOTAL MAIS ALTO", smallFont, muted, 12, 8);
                for (int tick = 0; tick <= 4; tick++)
                {
                    int x = plotLeft + (plotRight - plotLeft) * tick / 4;
                    g.DrawLine(grid, x, plotTop, x, plotBottom);
                    string tickText = ShortMoney(maximum * tick / 4.0);
                    SizeF size = g.MeasureString(tickText, smallFont);
                    g.DrawString(tickText, smallFont, muted, x - size.Width / 2, Height - 16);
                }
                float rowHeight = Math.Max(15, (plotBottom - plotTop) / (float)offers.Count);
                for (int i = 0; i < offers.Count; i++)
                {
                    LoanOffer offer = offers[i];
                    bool best = Math.Abs(offer.TotalPaid - minimum) < 0.005;
                    float centerY = plotTop + rowHeight * (i + 0.5f);
                    string name = offer.Name ?? "Proposta";
                    if (name.Length > 17) name = name.Substring(0, 16) + "…";
                    g.DrawString(name, smallFont, best ? gold : text, 12, centerY - 7);
                    int barRight = plotLeft + (int)Math.Round((plotRight - plotLeft) * Math.Max(0, offer.TotalPaid) / maximum);
                    using (Pen bar = new Pen(best ? Color.FromArgb(222, 165, 89) : Color.FromArgb(78, 139, 139), Math.Max(7, Math.Min(13, rowHeight * 0.58f))))
                    {
                        bar.StartCap = LineCap.Round;
                        bar.EndCap = LineCap.Round;
                        g.DrawLine(bar, plotLeft, centerY, barRight, centerY);
                    }
                    string amount = FinanceUi.FormatMoney(offer.TotalPaid);
                    g.DrawString(amount, labelFont, best ? gold : text, plotRight + 10, centerY - 8);
                }
            }
        }

        private static string ShortMoney(double value)
        {
            if (value >= 1000000000) return "R$ " + (value / 1000000000).ToString("0.#", FinanceUi.Brazilian) + " bi";
            if (value >= 1000000) return "R$ " + (value / 1000000).ToString("0.#", FinanceUi.Brazilian) + " mi";
            if (value >= 10000) return "R$ " + (value / 1000).ToString("0.#", FinanceUi.Brazilian) + " mil";
            return "R$ " + value.ToString("N0", FinanceUi.Brazilian);
        }
    }
}
