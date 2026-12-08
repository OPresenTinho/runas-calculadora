# Rún — Calculadora Nórdica

Calculadora desktop para Windows com tema nórdico, moldura de ferro com rebites e espigões decorativos, brasão vetorial e mascote viking ilustrado em quatro estados. O guerreiro agora aparece maior no canto inferior direito do painel do histórico, separado da lista para não cobrir contas nem botões. Ao concluir uma conta, a animação de grito roda sem bloquear a calculadora.

A barra de título e as abas usam a mesma paleta escura e dourada do restante do aplicativo, com botões próprios para minimizar e fechar.

## Atualizações automáticas

A calculadora consulta o GitHub ao iniciar, no máximo uma vez a cada 6 horas. Quando encontra uma versão nova, mostra uma confirmação, baixa o instalador e confere o SHA-256 antes de instalar. O app fecha durante a troca e abre novamente ao concluir. O botão **Atualizações** permite conferir manualmente. A atualização usa os releases públicos do repositório; nenhuma senha ou token do GitHub fica dentro do aplicativo.

O fluxo `.github/workflows/publish-release.yml` compila a calculadora e cria uma nova versão sempre que o código atualizado chega à branch `main`. Cada release recebe o instalador, o executável portátil e um `latest.json` com o endereço e a verificação do instalador.

As abas agora entram com um deslize curto e a faixa dourada acompanha a seleção. Os botões têm realce gradual ao passar o mouse, os resultados recebem um brilho breve e a interface usa desenho em buffer para reduzir cintilação.

A trilha ambiente original toca em volume leve e pode ser desligada no botão ♫. Os efeitos do guerreiro têm controle separado (FX) e tocam junto com a música. O grito de batalha curto é um áudio CC0 1.0 do SFXMint: [Battle Shout 04](https://sfxmint.com/sounds/battle-shout-04). Os quatro estados do mascote, a trilha e o grito são incorporados ao executável.

O visor permite copiar o número atual com **Ctrl+C** e colar um número com **Ctrl+V**. Também há as opções **Copiar valor** e **Colar número** ao clicar com o botão direito no visor. Números com vírgula ou ponto decimal são aceitos.

A aba **Criptomoedas** permite pesquisar ativos por nome ou sigla e comparar até 12 mercados spot de corretoras diferentes. Os preços e volumes são convertidos para reais pela CoinPaprika; selecione um mercado e clique em **Usar cotação** para enviar o valor à calculadora. A busca consulta apenas a moeda pedida e a cotação selecionada se atualiza automaticamente a cada 3 minutos enquanto a aba está aberta. A API gratuita não exige chave, tem quota mensal de 20.000 chamadas e cobertura limitada aos ativos disponíveis no plano. É necessária conexão com a internet; os dados podem ter atraso e servem como referência. A aba exibe o crédito **Powered by CoinPaprika**.

A aba **Juros Compostos** estima o saldo final a partir do valor inicial, de aportes mensais, da taxa mensal ou anual efetiva e do prazo. Ela mostra o total investido, os juros acumulados e a evolução mês a mês. Os aportes são considerados no fim de cada mês e a taxa anual efetiva é convertida para uma taxa mensal equivalente.

A aba **Meta de Investimento** calcula quanto guardar por mês para atingir um valor desejado em determinado prazo. Você pode informar quanto já tem investido e uma taxa mensal ou anual efetiva; a tela mostra o aporte sugerido, o saldo estimado e a evolução mês a mês.

A aba **Empréstimos e Financiamentos** simula parcelas pelos sistemas Price ou SAC e mostra a primeira parcela, os juros totais, o total pago e a evolução do saldo devedor. É uma estimativa matemática; tarifas, seguros e impostos do credor não estão incluídos.

A aba **Conversor de Moedas** converte entre BRL, USD e EUR usando a API pública [Frankfurter](https://frankfurter.dev/), sem chave. Ela mostra o horário local da consulta e a data da taxa publicada pela fonte. São taxas de referência, não cotações de compra e venda em tempo real.

A aba **Conversor de Medidas** converte temperatura (°C, °F e K), distância, peso e volume localmente, sem precisar de internet.

A aba **Aposentadoria** estima a reserva necessária para uma renda mensal pelo período escolhido. Ela calcula o aporte mensal para o prazo desejado e também o tempo estimado com o aporte informado. As taxas são reais, já descontadas da inflação, e os valores representam poder de compra atual.

## Versão 2.0 — Finanças pessoais

A nova aba **Finanças** reúne controle de gastos com salvamento local, orçamento mensal ligado aos lançamentos, comparação de propostas Price e SAC, gráfico de aportes e saldo projetado e exportação de relatórios em CSV e PDF. Os dados ficam em `%LOCALAPPDATA%\RunasCalculator\FinanceData` e permanecem no computador.

Na versão **2.1**, o gráfico de investimentos usa escala monetária arredondada, legenda mais clara, área colorida, marcação dos períodos e detalhes mensais ao passar o cursor. A comparação de empréstimos também ganha um gráfico de barras com o custo total; a proposta mais barata fica destacada.

Para criar uma versão nova sem substituir os arquivos da versão anterior, gere a compilação em uma pasta separada:

```powershell
$env:RUNAS_BUILD_OUTPUT_DIR = "$PWD\Versao_2"
.\build.ps1
```

Selecione uma moeda e clique em **Usar cotação** (ou dê duplo clique na linha) para enviar o preço atual à calculadora. Depois, continue a conta normalmente — por exemplo, multiplique o preço por uma quantidade da moeda.

## Instalar ou atualizar

Para instalar a versão 2.1, abra `Versao_2_1/Instalador_Runas.exe` e escolha **Instalar Rún**. Ele atualiza a cópia instalada no Windows, cria o atalho **Rún Calculadora** no menu Iniciar e registra a opção para desinstalar. As pastas das versões anteriores permanecem separadas.

## Executável portátil

Use `Versao_2_1/Calculadora.exe` para abrir a versão nova sem instalá-la. As versões anteriores continuam nas respectivas pastas `Versao_2` e `dist`.

## Compilar

No Windows com .NET Framework 4.x Developer Pack, execute no PowerShell:

```powershell
.\build.ps1
```

O instalador e a calculadora serão gerados em `dist`. Para criar uma versão paralela, defina `RUNAS_BUILD_OUTPUT_DIR` para uma pasta diferente, como `Versao_2`.

Para que uma compilação local também verifique atualizações deste repositório, informe `RUNAS_GITHUB_REPOSITORY` no formato `conta/nome-do-repositorio`. O fluxo automático configura esse endereço usando o próprio repositório.
