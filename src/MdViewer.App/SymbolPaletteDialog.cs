using System.Drawing;
using System.Windows.Forms;
using MdViewer.Render.Theming;

namespace MdViewer.App;

/// <summary>Symbol, formula and snippet palette: pick an entry and insert it at the caret.</summary>
public sealed class SymbolPaletteDialog : Form
{
    private static readonly (string Category, Entry[] Entries)[] Catalog =
    [
        ("Греческие буквы", [
            new("α alpha", "α"), new("β beta", "β"), new("γ gamma", "γ"), new("δ delta", "δ"),
            new("ε epsilon", "ε"), new("ζ zeta", "ζ"), new("η eta", "η"), new("θ theta", "θ"),
            new("κ kappa", "κ"), new("λ lambda", "λ"), new("μ mu", "μ"), new("ν nu", "ν"),
            new("ξ xi", "ξ"), new("π pi", "π"), new("ρ rho", "ρ"), new("σ sigma", "σ"),
            new("τ tau", "τ"), new("φ phi", "φ"), new("χ chi", "χ"), new("ψ psi", "ψ"),
            new("ω omega", "ω"), new("Γ Gamma", "Γ"), new("Δ Delta", "Δ"), new("Θ Theta", "Θ"),
            new("Λ Lambda", "Λ"), new("Ξ Xi", "Ξ"), new("Π Pi", "Π"), new("Σ Sigma", "Σ"),
            new("Φ Phi", "Φ"), new("Ψ Psi", "Ψ"), new("Ω Omega", "Ω"),
        ]),
        ("Операторы и отношения", [
            new("умножение ×", "×"), new("деление ÷", "÷"), new("плюс-минус ±", "±"),
            new("минус-плюс ∓", "∓"), new("примерно ≈", "≈"), new("не равно ≠", "≠"),
            new("меньше-равно ≤", "≤"), new("больше-равно ≥", "≥"), new("пропорционально ∝", "∝"),
            new("сумма ∑", "∑"), new("произведение ∏", "∏"), new("интеграл ∫", "∫"),
            new("двойной интеграл ∬", "∬"), new("тройной интеграл ∭", "∭"), new("контурный ∮", "∮"),
            new("частная производная ∂", "∂"), new("набла ∇", "∇"), new("бесконечность ∞", "∞"),
            new("принадлежит ∈", "∈"), new("не принадлежит ∉", "∉"), new("подмножество ⊂", "⊂"),
            new("подмножество или равно ⊆", "⊆"), new("объединение ∪", "∪"), new("пересечение ∩", "∩"),
            new("для всех ∀", "∀"), new("существует ∃", "∃"), new("пустое множество ∅", "∅"),
            new("корень √", "√"), new("градус °", "°"), new("штрих ′", "′"), new("двойной штрих ″", "″"),
            new("среднее ⟨x⟩", "⟨x⟩"), new("скалярное произведение ·", "·"), new("норма ‖x‖", "‖x‖"),
        ]),
        ("Стрелки", [
            new("вправо →", "→"), new("влево ←", "←"), new("вверх ↑", "↑"), new("вниз ↓", "↓"),
            new("в обе стороны ↔", "↔"), new("следует ⇒", "⇒"), new("влечёт ⇔", "⇔"),
            new("равновесие ⇌", "⇌"), new("отображает ↦", "↦"), new("длинная ⟶", "⟶"),
        ]),
        ("Физика и единицы", [
            new("ом Ω", "Ω"), new("ангстрем Å", "Å"), new("микро µ", "µ"), new("градус Цельсия °C", "°C"),
            new("постоянная Планка ℏ", "ℏ"), new("элементарный заряд e", "e"), new("мкОм·см µΩ·см", "µΩ·см"),
            new("ёмкость 10 мкФ", "10 мкФ"), new("напряжение 3,7 В", "3,7 В"), new("ток 2,5 А", "2,5 А"),
            new("ёмкость 2000 мА·ч", "2000 мА·ч"), new("энергия 12 кВт·ч", "12 кВт·ч"),
            new("частота 50 Гц", "50 Гц"), new("давление 101 кПа", "101 кПа"),
            new("температура −20 °C", "−20 °C"), new("плотность 1,2 г/см³", "1,2 г/см³"),
        ]),
        ("Химия", [
            new("H₂O", "H₂O"), new("CO₂", "CO₂"), new("H₂SO₄", "H₂SO₄"), new("CH₄", "CH₄"),
            new("NH₃", "NH₃"), new("C₂H₅OH", "C₂H₅OH"), new("Na⁺", "Na⁺"), new("Cl⁻", "Cl⁻"),
            new("SO₄²⁻", "SO₄²⁻"), new("NO₃⁻", "NO₃⁻"), new("e⁻", "e⁻"), new("hν", "hν"),
            new("Δ", "Δ"), new("реакция →", "→"), new("равновесие ⇌", "⇌"),
        ]),
        ("Формулы (LaTeX)", [
            new("дробь", "$\\frac{a}{b}$"), new("корень", "$\\sqrt{x}$"),
            new("корень n-й степени", "$\\sqrt[n]{x}$"), new("степень", "$a^{n}$"),
            new("индекс", "$a_{i}$"), new("сумма", "$\\sum_{i=1}^{n} x_i$"),
            new("интеграл", "$\\int_a^b f(x)\\,dx$"), new("предел", "$\\lim_{x \\to 0} \\frac{\\sin x}{x}$"),
            new("матрица", "$\\begin{pmatrix} a & b \\\\ c & d \\end{pmatrix}$"),
            new("система", "$\\begin{cases} x + y = 1 \\\\ x - y = 0 \\end{cases}$"),
            new("вектор", "$\\vec{F} = m\\vec{a}$"), new("квант", "$\\hbar\\omega$"),
            new("уравнение Максвелла", "$\\nabla \\cdot \\vec{E} = \\frac{\\rho}{\\varepsilon_0}$"),
            new("количество с единицей", "$\\qty{5}{\\milli\\volt}$"),
            new("формула вещества", "$\\ce{H2SO4}$"), new("бра-кет", "$\\braket{\\psi|\\phi}$"),
            new("производная", "$\\dv{f}{x}$"), new("цвет", "$\\textcolor{red}{x}$"),
            new("номер формулы", "$$ E = mc^2 \\tag{1} $$"),
        ]),
        ("Шаблоны", [
            new("схема flowchart", "```mermaid\nflowchart LR\n    A[Начало] --> B[Шаг]\n    B --> C[Конец]\n```\n"),
            new("схема sequence", "```mermaid\nsequenceDiagram\n    Alice->>Bob: Привет\n    Bob-->>Alice: Ответ\n```\n"),
            new("схема ER", "```mermaid\nerDiagram\n    CUSTOMER ||--o{ ORDER : places\n```\n"),
            new("диаграмма Ганта", "```mermaid\ngantt\n    title План\n    dateFormat YYYY-MM-DD\n    section Этап 1\n    Задача :a1, 2026-01-01, 3d\n```\n"),
            new("таблица", "| Колонка 1 | Колонка 2 |\n| --- | --- |\n|  |  |\n"),
            new("врезка NOTE", "> [!NOTE]\n> Текст заметки\n"),
            new("сворачиваемый блок", "<details>\n<summary>Подробности</summary>\n\nТекст\n\n</details>\n"),
            new("блок кода", "```csharp\n// код\n```\n"),
            new("front matter", "---\ntitle: Заголовок\ntags: [документ]\n---\n\n"),
        ]),
    ];

    private readonly Theme _theme;

    private readonly ListBox _categories;
    private readonly ListBox _items;
    public SymbolPaletteDialog(Theme theme)
    {
        _theme = theme;
        Text = L.T("symbols.title");
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(600, 420);
        BackColor = theme.Colors.Surface;
        ForeColor = theme.Colors.Text;
        Font = new Font("Segoe UI", 9.5f);

        _categories = new ListBox
        {
            Location = new Point(16, 16),
            Size = new Size(174, 330),
            IntegralHeight = false,
            BackColor = theme.IsDark ? theme.Colors.Elevated : Color.White,
            ForeColor = theme.Colors.Text,
            BorderStyle = BorderStyle.FixedSingle,
        };
        _items = new ListBox
        {
            Location = new Point(200, 16),
            Size = new Size(ClientSize.Width - 216, 330),
            IntegralHeight = false,
            BackColor = theme.IsDark ? theme.Colors.Elevated : Color.White,
            ForeColor = theme.Colors.Text,
            BorderStyle = BorderStyle.FixedSingle,
        };

        foreach ((string category, _) in Catalog)
        {
            _categories.Items.Add(category);
        }

        _categories.SelectedIndexChanged += (_, _) => FillItems();
        _items.DoubleClick += (_, _) => Accept();

        var insert = new Button
        {
            Text = L.T("symbols.insert"),
            Location = new Point(ClientSize.Width - 190, ClientSize.Height - 46),
            Size = new Size(86, 30),
            FlatStyle = FlatStyle.System,
        };
        insert.Click += (_, _) => Accept();

        var close = new Button
        {
            Text = L.T("replace.close"),
            Location = new Point(ClientSize.Width - 98, ClientSize.Height - 46),
            Size = new Size(82, 30),
            FlatStyle = FlatStyle.System,
            DialogResult = DialogResult.Cancel,
        };

        Controls.AddRange([_categories, _items, insert, close]);
        AcceptButton = insert;
        CancelButton = close;
        _categories.SelectedIndex = 0;
    }


    public string? InsertedText { get; private set; }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        WindowChrome.Apply(Handle, _theme.IsDark, _theme.Colors.Surface, _theme.Colors.Text);
    }


    private void FillItems()
    {
        _items.Items.Clear();
        int index = _categories.SelectedIndex;
        if (index < 0 || index >= Catalog.Length)
        {
            return;
        }

        foreach (Entry entry in Catalog[index].Entries)
        {
            string preview = entry.Insert.Replace("\n", " ↵ ", StringComparison.Ordinal);
            if (preview.Length > 64)
            {
                preview = preview[..61] + "…";
            }

            _items.Items.Add($"{entry.Name}  —  {preview}");
        }

        if (_items.Items.Count > 0)
        {
            _items.SelectedIndex = 0;
        }
    }


    private void Accept()
    {
        int category = _categories.SelectedIndex;
        int item = _items.SelectedIndex;
        if (category < 0 || category >= Catalog.Length || item < 0 || item >= Catalog[category].Entries.Length)
        {
            return;
        }

        InsertedText = Catalog[category].Entries[item].Insert;
        DialogResult = DialogResult.OK;
        Close();
    }


    private sealed record Entry(string Name, string Insert);
}
