# DanfeSharp

DanfeSharp é uma biblioteca em C# que permite a geração do DANFE em formato PDF.

A biblioteca PDF Clown é utilizada para a escrita dos arquivos em PDF.

Exemplo de uso:
```csharp

using DanfeSharp;
using DanfeSharp.Modelo;

//Cria o modelo a partir do arquivo Xml da NF-e.
var modelo = DanfeViewModelCreator.CriarDeArquivoXml("nfe.xml");


//O modelo também pode ser criado e preenchido de outra forma.
var modelo = new DanfeViewModel()
{
    NfNumero = 123456,
    NfSerie = 123,
    ChaveAcesso = "123456987...",
    Emitente = new EmpresaViewModel()
    {
        CnpjCpf = "123456...",
        Nome = "DanfeSharp Ltda",    
	...


//Inicia o Danfe com o modelo criado
using (var danfe = new Danfe(modelo))
{
	danfe.Gerar();
	danfe.Salvar("danfe.pdf");
}
```

## Valores com IBS, CBS e IS (NT 2026.010 v1.10)

O DANFE normal (retrato e paisagem) das notas emitidas a partir de 01/03/2027 imprime os valores comerciais, com IBS, CBS e IS,
em VLR UNIT, VLR TOTAL, total dos produtos, frete, seguro, desconto e outras despesas. O leiaute da NF-e não tem campos
para esses valores, então eles são calculados ao ler o XML:

- os tributos de cada item (`vIBS`, `vCBS`, `vIS`, `vTotIBSMonoItem` e `vTotCBSMonoItem`) são distribuídos na proporção do produto,
  frete, seguro, outras despesas e desconto. A diferença de arredondamento fica no produto;
- o valor total da nota é o `vNFTot` do XML. Se ele não existir, é o `vNF` mais os tributos dos itens;
- bases de cálculo, alíquotas e valores dos tributos são sempre os do XML.

São mantidos os valores do XML nas importações (CFOP 3xxx) e quando o `vNFTot` não corresponde ao `vNF` mais os tributos.

**Período de teste.** Nas notas emitidas até 28/02/2027, os tributos são impressos, mas não somados: o valor total é sempre o
`vNF`, mesmo que o `vNFTot` traga os tributos. É o que determina a NT 2025.002 v1.62: até essa data, os valores de IBS e CBS
"não devem compor o valor a pagar". A data está em
`CalculadoraValoresComerciais.DataInicioCobranca` e vale para todos os formatos.

O preço calculado pode diferir em centavos do preço anunciado ao adquirente. Se o sistema conhece o preço exato, informe-o
antes de criar o `Danfe`. O que for informado é impresso no lugar do valor calculado, sem recalcular os demais:

```csharp
modelo.Produtos[0].ValorUnitarioComercial = 55.00;
modelo.Produtos[0].ValorTotalComercial = 110.00;
modelo.CalculoImposto.ValorTotalProdutosComercial = 413.90;
// Também: ValorFreteComercial, ValorSeguroComercial, DescontoComercial, OutrasDespesasComercial e ValorTotalNotaComTributos.
```

As propriedades com os valores do XML (`ValorUnitario`, `ValorTotal`, `ValorTotalNota` etc.) não são alteradas.

Nos formatos simplificados, para as mesmas notas:

- **Etiqueta**: o valor total da nota e os itens, se exibidos, incluem os tributos;
- **Tipo 2**: os itens, acréscimos e desconto continuam com os valores do XML, porque a NT 2026.003 imprime os tributos em
  linhas próprias ("(+) CBS", "(+) IBS" e "(+) IS"). O "Valor a Pagar" vem depois dessas linhas, já com os tributos, e é
  impresso mesmo sem acréscimo ou desconto. Os preços comerciais informados por item não são usados neste formato.

## Formato do DANFE (tpImp)

Ao ler o XML, o formato do documento é definido pelo campo `tpImp` da NF-e, sem mudança na forma de chamar a biblioteca:

| tpImp | Formato gerado |
|-------|----------------|
| 0 | Nenhum: a geração lança `InvalidOperationException` (a nota declara que não há DANFE) |
| 1 | DANFE normal, retrato |
| 2 | DANFE normal, paisagem |
| 3 | DANFE Simplificado - Etiqueta (NT 2012/001 e NT 2020.004) |
| 4 e 5 | DANFE NFC-e (somente modelo 65) |
| 6 | DANFE Simplificado Tipo 2 (NT 2026.003 e NT 2026.002) |

São lidas a NF-e (modelo 55) e a NFC-e (modelo 65). Um modelo montado à mão usa o DANFE normal.

O formato pode ser forçado a cada geração alterando `modelo.Formato` antes de criar o `Danfe`. **As notas técnicas não
preveem a impressão num formato diferente do declarado no `tpImp`: quem força o formato assume a responsabilidade fiscal.**

```csharp
var modelo = DanfeViewModelCreator.CriarDeStringXml(textoXml);
modelo.Formato = FormatoDanfe.SimplificadoTipo2; // opcional: força o formato

using (var danfe = new Danfe(modelo))
{
	danfe.Gerar();
	danfe.Salvar("danfe.pdf");
}
```

Mesmo com o formato forçado, a geração é recusada quando:
- o DANFE Simplificado Tipo 2 ou o DANFE NFC-e não tem QR Code no XML (`infNFeSupl/qrCode`). A biblioteca não monta nem assina o QR Code;
- a NF-e foi emitida em contingência off-line (`tpEmis = 9`) e ainda não tem protocolo, e o formato é o DANFE normal;
- a NFC-e é forçada para outro formato, ou a NF-e para o DANFE NFC-e.

### Opções dos formatos simplificados e da NFC-e

As opções são passadas num segundo parâmetro, opcional, e são ignoradas no DANFE normal:

```csharp
var opcoes = new DanfeOpcoesSimplificado
{
	LarguraPapel = 80,                        // mm; padrão 80 no Tipo 2 e na NFC-e (mínimo 56) e 100 na Etiqueta (mínimo 55)
	AlturaPapel = null,                       // null = altura do conteúdo (bobina); 297 com largura 210 = A4, com quebra de página
	PosicaoQrCode = PosicaoQrCode.Automatica, // Lateral, Centralizado ou Automatica (centraliza em papéis estreitos)
	NfceResumido = false,                     // DANFE NFC-e sem os itens, se a UF permitir e o consumidor concordar
	ExibirItensEtiqueta = false,              // itens na Etiqueta (não exigidos pela NT 2020.004)
	ExibirValorTotalEtiqueta = true,          // pode ser suprimido (§ 15-A, NT 2020.004 v1.10)
	ProtocoloEpec = null                      // protocolo do evento EPEC, impresso na Etiqueta com tpEmis = 4
};

using (var danfe = new Danfe(modelo, opcoes))
{
	danfe.Gerar();
	danfe.Salvar("danfe.pdf");
}
```

### DANFE NFC-e

Segue o Manual de Padrões do DANFE NFC-e e QR Code, versão 6.1 (dezembro de 2026):

- o "Valor a Pagar" é sempre impresso, mesmo sem acréscimo ou desconto;
- o quadro "TRIBUTOS MERAMENTE INFORMATIVOS" traz os totais de CBS, IBS e IS do XML, depois das formas de pagamento, com a
  tributação monofásica em linhas próprias. Os tributos ausentes do XML são omitidos. O quadro informa se os tributos já
  estão incluídos no valor a pagar (notas emitidas a partir de 01/03/2027) ou não o compõem (até 28/02/2027);
- os tributos por item, facultativos, não são impressos;
- nas notas emitidas a partir de 01/03/2027, os itens, o desconto e os acréscimos incluem o IBS, a CBS e o IS, calculados como no
  DANFE normal. O preço unitário tem 2 casas ou, quando preciso, as que faltarem para que quantidade x preço feche com o
  total do item. O "Valor a Pagar" é o `vNFTot` ou, se ausente, o `vNF` mais os tributos;
- contingência off-line, pagamentos, troco e mensagens da SEFAZ funcionam como no Tipo 2, descrito a seguir.

### DANFE Simplificado Tipo 2

- O IPI e o ICMS-ST (com o FCP-ST) são impressos nos totais quando existirem, e o "Valor a Pagar" sai sempre que o total da
  nota difere do total dos itens. A NT 2026.003 não prevê essas linhas, mas sem elas o total não fecha com o valor pago.
- Lê também a NF-e sem protocolo (raiz `<NFe>`), como na contingência off-line.
- Na contingência off-line ainda não autorizada, imprime o aviso "EMITIDA EM CONTINGÊNCIA / Pendente de autorização" e gera
  as duas vias ("Via Consumidor" e "Via do Estabelecimento") como duas páginas do mesmo PDF. Com o protocolo, a nota é
  reimpressa numa via só, com o protocolo e sem o aviso.
- As formas de pagamento usam a tabela de meios de pagamento de 04/03/2026; para o código 99 é impressa a descrição do
  `xPag`. O troco é sempre impresso (0,00 quando não informado).
- As mensagens da SEFAZ do protocolo (`cMsg`/`xMsg`, autorização com alerta) são impressas na área de mensagem fiscal;
  para omiti-las, use `ExibirMensagensSefaz = false`.


