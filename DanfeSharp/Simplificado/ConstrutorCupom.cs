using System;
using System.Collections.Generic;
using System.Linq;
using DanfeSharp.Graphics;
using DanfeSharp.Modelo;
using org.pdfclown.documents.contents.xObjects;
using static DanfeSharp.Simplificado.ConstrutorComum;

namespace DanfeSharp.Simplificado
{
    /// <summary>
    /// Monta o DANFE NFC-e, conforme o Manual de Padrões do DANFE NFC-e, e o DANFE Simplificado Tipo 2, conforme a
    /// NT 2026.003, que adota as mesmas divisões I a IX. Diferem no título, na identificação da nota e nos tributos:
    /// o Tipo 2 soma o IBS, a CBS e o IS em linhas próprias; na NFC-e eles já estão no preço e são só informativos.
    /// </summary>
    internal class ConstrutorCupom
    {
        /// <summary>
        /// Largura útil mínima para o QR Code na lateral; abaixo disso ele é centralizado.
        /// </summary>
        private const float LarguraMinimaQrLateral = 70F;

        public const string TextoTituloTipo2 = "DANFE Simplificado Tipo 2";
        public const string TextoTituloNfce = "Documento Auxiliar da Nota Fiscal de Consumidor Eletrônica";
        public const string TextoTributosNfce = "TRIBUTOS MERAMENTE INFORMATIVOS";
        public const string TextoTributosIncluidos = "(Já incluídos no valor a pagar)";
        public const string TextoTributosNaoIncluidos = "(não compõem o valor a pagar)";
        public const string TextoTributosRodape = "Valores exibidos apenas para transparência tributária. Não alteram o valor total da NFC-e nem o valor a pagar.";
        public const string TextoContingenciaLinha1 = "EMITIDA EM CONTINGÊNCIA";
        public const string TextoContingenciaLinha2 = "Pendente de autorização";
        public const string TextoHomologacao = "EMITIDA EM AMBIENTE DE HOMOLOGAÇÃO - SEM VALOR FISCAL";
        public const string TextoViaConsumidor = "Via Consumidor";
        public const string TextoViaEstabelecimento = "Via do Estabelecimento";

        private readonly DanfeViewModel _Model;
        private readonly DanfeOpcoesSimplificado _Opcoes;
        private readonly XObject _Logo;
        private readonly float _LarguraConteudo;

        private readonly Fonte _Normal;
        private readonly Fonte _Negrito;
        private readonly Fonte _Pequena;
        private readonly Fonte _PequenaNegrito;
        private readonly Fonte _Titulo;
        private readonly Fonte _Destaque;

        public ConstrutorCupom(DanfeViewModel model, DanfeOpcoesSimplificado opcoes, Estilo estilo, XObject logo, float larguraConteudo)
        {
            _Model = model ?? throw new ArgumentNullException(nameof(model));
            _Opcoes = opcoes ?? throw new ArgumentNullException(nameof(opcoes));
            _Logo = logo;
            _LarguraConteudo = larguraConteudo;

            // Papéis estreitos usam fonte um pouco menor.
            float t = larguraConteudo < 60 ? 6.5F : 7.5F;
            _Normal = estilo.CriarFonteRegular(t);
            _Negrito = estilo.CriarFonteNegrito(t);
            _Pequena = estilo.CriarFonteRegular(t - 0.5F);
            _PequenaNegrito = estilo.CriarFonteNegrito(t - 0.5F);
            _Titulo = estilo.CriarFonteNegrito(t + 1.5F);
            _Destaque = estilo.CriarFonteNegrito(t + 1F);
        }

        private bool Nfce => _Model.Formato == FormatoDanfe.Nfce;

        private bool Contingencia => _Model.IsContingenciaOfflinePendente;

        /// <summary>
        /// Monta os itens de uma via. Na contingência off-line sem autorização, são duas vias.
        /// </summary>
        /// <param name="via">Texto da via, impresso ao lado da data de emissão, ou nulo quando há uma via só.</param>
        public List<ItemLayout> Montar(string via)
        {
            var itens = new List<ItemLayout>();

            void Separador() => itens.Add(new SeparadorLayout());

            itens.Add(DivisaoI());

            if (Contingencia) itens.Add(AvisoContingencia());
            else Separador();

            if (!Nfce || !_Opcoes.NfceResumido)
            {
                // Divisão II: um item de leiaute por produto, para permitir a quebra de página no A4.
                itens.Add(CabecalhoItens(_PequenaNegrito));
                itens.Add(new EspacoLayout(0.5F));
                // Tipo 2: a NT 2026.003 define os valores do item como vUnCom e vProd, e os tributos são somados à parte, na
                // divisão III-A. NFC-e: preço de gôndola, com os tributos.
                foreach (var p in _Model.Produtos) itens.Add(Item(p, _Pequena, Nfce));
                Separador();
            }

            var tributos = DivisaoIIIA();

            if (!Nfce && tributos != null && _Model.CalculoImposto.TributosSomadosAoTotal)
            {
                // Os tributos compõem o valor a pagar e são impressos antes dele (NT 2026.003, figura 4).
                itens.Add(Totais());
                Separador();
                itens.Add(tributos);
                Separador();
                itens.Add(new PilhaLayout(ValorAPagar(), Pagamentos()));
            }
            else
            {
                var divisaoIII = Totais();
                if (DeveImprimirValorAPagar) divisaoIII.Adicionar(ValorAPagar());
                itens.Add(divisaoIII.Adicionar(Pagamentos()));

                if (tributos != null)
                {
                    Separador();
                    itens.Add(tributos);
                }
            }

            Separador();
            itens.Add(DivisaoIV());
            Separador();
            itens.Add(DivisoesVaVII(via));

            var fiscal = DivisaoVIII();
            if (fiscal != null)
            {
                Separador();
                itens.Add(fiscal);
            }

            var contribuinte = DivisaoIX();
            if (contribuinte != null)
            {
                Separador();
                itens.Add(contribuinte);
            }

            return itens;
        }

        /// <summary>
        /// Divisão I - cabeçalho: CNPJ/CPF, razão social, endereço completo sem o país e o título do documento.
        /// </summary>
        private ItemLayout DivisaoI()
        {
            var e = _Model.Emitente;
            var documento = Formatador.FormatarCpfCnpj(e.CnpjCpf);

            var dados = new PilhaLayout(
                new TextoLayout(e.RazaoSocial, _Destaque),
                Campo(IsCpf(e.CnpjCpf) ? "CPF:" : "CNPJ:", documento, _Negrito, _Normal),
                new TextoLayout(EnderecoCompleto(e), _Pequena));

            ItemLayout cabecalho = dados;

            if (_Logo != null)
            {
                float lado = Math.Min(18F, _LarguraConteudo * 0.25F);
                cabecalho = new ColunasLayout(Coluna.Fixa(new ImagemLayout(_Logo, lado), lado), Coluna.Proporcional(dados)) { Espacamento = 2 };
            }

            return new PilhaLayout(cabecalho, new EspacoLayout(1), new TextoLayout(Nfce ? TextoTituloNfce : TextoTituloTipo2, Nfce ? _Negrito : _Titulo, AlinhamentoHorizontal.Centro));
        }

        /// <summary>
        /// Texto obrigatório em contingência, em destaque, centralizado e entre linhas (NT 2026.003, item 3.1.9).
        /// </summary>
        private ItemLayout AvisoContingencia()
        {
            return new PilhaLayout(
                new SeparadorLayout(false),
                new TextoLayout(TextoContingenciaLinha1, _Destaque, AlinhamentoHorizontal.Centro),
                new TextoLayout(TextoContingenciaLinha2, _Destaque, AlinhamentoHorizontal.Centro),
                new SeparadorLayout(false));
        }

        // Na NFC-e, os valores incluem o IBS, a CBS e o IS, como o preço dos itens; no Tipo 2, são os do XML.
        private double ValorItens
        {
            get
            {
                var c = _Model.CalculoImposto;
                return (Nfce ? c.ValorTotalProdutosComercial : null) ?? c.ValorTotalProdutos ?? _Model.Produtos.Sum(x => x.ValorTotal);
            }
        }

        private double Acrescimos
        {
            get
            {
                var c = _Model.CalculoImposto;
                if (!Nfce) return c.ValorFrete + c.ValorSeguro + c.OutrasDespesas;
                return (c.ValorFreteComercial ?? c.ValorFrete) + (c.ValorSeguroComercial ?? c.ValorSeguro) + (c.OutrasDespesasComercial ?? c.OutrasDespesas);
            }
        }

        private double Desconto => (Nfce ? _Model.CalculoImposto.DescontoComercial : null) ?? _Model.CalculoImposto.Desconto;

        /// <summary>
        /// Na NFC-e, o valor a pagar é sempre impresso (Manual, versão 6.1, item 3.1.3). No Tipo 2, a NT 2026.003 o prevê se
        /// houver acréscimo ou desconto; ele também é impresso quando o total da nota difere do total dos itens por outro
        /// motivo, como IPI e ICMS-ST, para fechar com o valor pago.
        /// </summary>
        private bool DeveImprimirValorAPagar => Nfce || Acrescimos > 0 || Desconto > 0 ||
            Math.Abs(_Model.CalculoImposto.ValorFinalNota - ValorItens) >= 0.005;

        /// <summary>
        /// ICMS-ST com o FCP-ST, que também é somado ao total da nota.
        /// </summary>
        private double IcmsSt => _Model.CalculoImposto.ValorIcmsSt + (_Model.CalculoImposto.vFCPST ?? 0);

        /// <summary>
        /// Divisão III - totais, sem o IBS, a CBS e o IS. O IPI e o ICMS-ST, não previstos pela NT 2026.003, são impressos quando
        /// existirem, porque são somados ao total da nota.
        /// </summary>
        private PilhaLayout Totais()
        {
            var p = new PilhaLayout();

            p.Adicionar(LinhaValor("Qtde. total de itens", _Model.Produtos.Count.ToString(Formatador.Cultura), _Normal, _Normal));
            p.Adicionar(LinhaValor("Valor total R$", Moeda(ValorItens), _Normal, _Normal));

            if (Acrescimos > 0) p.Adicionar(LinhaValor("Acréscimos (frete, seguro e outras despesas) R$", Moeda(Acrescimos), _Normal, _Normal));
            if (Desconto > 0) p.Adicionar(LinhaValor("Desconto R$", Moeda(Desconto), _Normal, _Normal));
            if (_Model.CalculoImposto.ValorIpi > 0) p.Adicionar(LinhaValor("IPI R$", Moeda(_Model.CalculoImposto.ValorIpi), _Normal, _Normal));
            if (IcmsSt > 0) p.Adicionar(LinhaValor("ICMS-ST R$", Moeda(IcmsSt), _Normal, _Normal));

            return p;
        }

        /// <summary>
        /// Valor final da nota: vNFTot, se informado, ou vNF.
        /// </summary>
        private ItemLayout ValorAPagar() => LinhaValor("Valor a Pagar R$", Moeda(_Model.CalculoImposto.ValorFinalNota), _Negrito, _Negrito);

        /// <summary>
        /// Divisão III - formas de pagamento e troco.
        /// </summary>
        private ItemLayout Pagamentos()
        {
            var p = new PilhaLayout(new EspacoLayout(1));
            p.Adicionar(LinhaValor("FORMA PAGAMENTO", "VALOR PAGO R$", _Negrito, _Negrito));

            foreach (var pag in _Model.Pagamentos)
                p.Adicionar(LinhaValor(pag.Descricao, Moeda(pag.Valor), _Normal, _Normal));

            // O troco é obrigatório, mesmo quando não informado no XML.
            p.Adicionar(LinhaValor("Troco R$", Moeda(_Model.ValorTroco ?? 0), _Normal, _Normal));

            return p;
        }

        /// <summary>
        /// Soma dos valores informados, ou nulo quando nenhum foi.
        /// </summary>
        private static double? Somar(params double?[] valores) => valores.Any(x => x.HasValue) ? valores.Sum() : null;

        /// <summary>
        /// Divisão III-A - IBS, CBS e IS, quando existirem no XML, incluída a tributação monofásica (própria e sujeita a retenção),
        /// que também compõe o total da nota. O IS só aparece se for maior que zero.
        /// </summary>
        private ItemLayout DivisaoIIIA()
        {
            if (Nfce) return TributosNfce();

            var c = _Model.CalculoImposto;
            var p = new PilhaLayout();

            var cbs = Somar(c.ValorCbs, c.ValorCbsMonofasica, c.ValorCbsMonofasicaRetencao);
            var ibs = Somar(c.ValorIbsUf, c.ValorIbsMun, c.ValorIbsMonofasico, c.ValorIbsMonofasicoRetencao);

            if (cbs.HasValue) p.Adicionar(LinhaValor("(+) CBS R$", Moeda(cbs), _Normal, _Normal));
            if (ibs.HasValue) p.Adicionar(LinhaValor("(+) IBS R$", Moeda(ibs), _Normal, _Normal));

            if (c.ValorIs.HasValue && c.ValorIs.Value > 0)
                p.Adicionar(LinhaValor("(+) IS R$", Moeda(c.ValorIs), _Normal, _Normal));

            return p.Itens.Count > 0 ? p : null;
        }

        /// <summary>
        /// Quadro de tributos da NFC-e, só informativo (Manual do DANFE NFC-e, versão 6.1, item 3.1.3 e figura E). A tributação
        /// monofásica sai em linhas próprias. Os tributos sem valor no XML são omitidos.
        /// </summary>
        private ItemLayout TributosNfce()
        {
            var c = _Model.CalculoImposto;
            var linhas = new PilhaLayout();

            void Linha(string rotulo, double? valor, bool omitirZero)
            {
                if (!valor.HasValue || (omitirZero && valor.Value <= 0)) return;
                linhas.Adicionar(LinhaValor(rotulo, Moeda(valor), _Normal, _Normal));
            }

            Linha("CBS R$", c.ValorCbs, false);
            Linha("IBS R$", Somar(c.ValorIbsUf, c.ValorIbsMun), false);
            Linha("IS R$", c.ValorIs, true);
            Linha("CBS Monof. R$", Somar(c.ValorCbsMonofasica, c.ValorCbsMonofasicaRetencao), true);
            Linha("IBS Monof. R$", Somar(c.ValorIbsMonofasico, c.ValorIbsMonofasicoRetencao), true);

            if (linhas.Itens.Count == 0) return null;

            return new PilhaLayout(
                new TextoLayout(TextoTributosNfce, _Negrito, AlinhamentoHorizontal.Centro),
                new TextoLayout(c.TributosSomadosAoTotal ? TextoTributosIncluidos : TextoTributosNaoIncluidos, _Normal, AlinhamentoHorizontal.Centro),
                linhas,
                new TextoLayout(TextoTributosRodape, _Pequena, AlinhamentoHorizontal.Centro));
        }

        /// <summary>
        /// Divisão IV - consulta pela chave de acesso.
        /// </summary>
        private ItemLayout DivisaoIV()
        {
            var p = new PilhaLayout(new TextoLayout("Consulte pela Chave de Acesso em", _Negrito, AlinhamentoHorizontal.Centro));

            if (!string.IsNullOrWhiteSpace(_Model.UrlConsultaChave))
                p.Adicionar(new TextoLayout(_Model.UrlConsultaChave, _Normal, AlinhamentoHorizontal.Centro));

            p.Adicionar(new TextoLayout(Formatador.FormatarChaveAcesso(_Model.ChaveAcesso ?? string.Empty), _Normal, AlinhamentoHorizontal.Centro));
            return p;
        }

        /// <summary>
        /// Divisões V (QR Code), VI (consumidor) e VII (identificação e protocolo).
        /// </summary>
        private ItemLayout DivisoesVaVII(string via)
        {
            var qr = new QrCodeLayout(_Model.QrCode, _Opcoes.TamanhoQrCode);

            bool lateral = _Opcoes.PosicaoQrCode == PosicaoQrCode.Lateral ||
                (_Opcoes.PosicaoQrCode == PosicaoQrCode.Automatica && _LarguraConteudo >= LarguraMinimaQrLateral);

            var textos = new PilhaLayout(DivisaoVI(), new EspacoLayout(1.5F), DivisaoVII(via));

            if (Contingencia)
            {
                textos.Adicionar(new EspacoLayout(1));
                textos.Adicionar(new TextoLayout(TextoContingenciaLinha1, _Negrito));
                textos.Adicionar(new TextoLayout(TextoContingenciaLinha2, _Negrito));
            }

            if (lateral)
                return new ColunasLayout(Coluna.Fixa(qr, qr.Lado), Coluna.Proporcional(textos)) { Espacamento = 2 };

            return new PilhaLayout(textos, new EspacoLayout(1), new CentralizadoLayout(qr, qr.Lado));
        }

        /// <summary>
        /// Indica se o endereço de entrega é obrigatório: na NFC-e, na entrega em domicílio (indPres = 4); no Tipo 2, em toda
        /// operação não presencial (NT 2026.003, item 3.1.7), isto é, internet (2), teleatendimento (3), entrega em
        /// domicílio (4) e outros (9).
        /// </summary>
        private bool ExigeEnderecoEntrega
        {
            get
            {
                var i = _Model.IndicadorPresenca;
                return i == 4 || (!Nfce && (i == 2 || i == 3 || i == 9));
            }
        }

        /// <summary>
        /// Divisão VI - identificação do consumidor, com o endereço de entrega quando exigido.
        /// </summary>
        private ItemLayout DivisaoVI()
        {
            var d = _Model.Destinatario;
            var p = new PilhaLayout();

            if (!string.IsNullOrWhiteSpace(d?.CnpjCpf))
                p.Adicionar(Campo(IsCpf(d.CnpjCpf) ? "CONSUMIDOR CPF:" : "CONSUMIDOR CNPJ:", Formatador.FormatarCpfCnpj(d.CnpjCpf), _Negrito, _Normal));
            else if (!string.IsNullOrWhiteSpace(d?.IdEstrangeiro))
                p.Adicionar(Campo("CONSUMIDOR ID. ESTRANGEIRO:", d.IdEstrangeiro.Trim(), _Negrito, _Normal));
            else
                p.Adicionar(new TextoLayout("CONSUMIDOR NÃO IDENTIFICADO", _Negrito));

            if (!string.IsNullOrWhiteSpace(d?.RazaoSocial))
                p.Adicionar(new TextoLayout(d.RazaoSocial.Trim(), _Normal));

            if (ExigeEnderecoEntrega)
            {
                var endereco = _Model.LocalEntrega != null ? EnderecoCompleto(_Model.LocalEntrega) : (d != null ? EnderecoCompleto(d) : null);

                if (!string.IsNullOrWhiteSpace(endereco))
                    p.Adicionar(Campo("Entrega:", endereco, _Negrito, _Pequena));
            }

            return p;
        }

        /// <summary>
        /// Divisão VII - número, série, emissão e protocolo de autorização (suprimido na contingência).
        /// </summary>
        private ItemLayout DivisaoVII(string via)
        {
            var p = new PilhaLayout();

            p.Adicionar(new TextoLayout($"{(Nfce ? "NFC-e" : "NF-e")} nº {NumeroNf(_Model.NfNumero)}  Série {_Model.NfSerie}", _Negrito));

            // Na contingência, a via é identificada ao lado da data e hora da emissão (NT 2026.003, item 3.1.9).
            p.Adicionar(new TextoLayout(AlinhamentoHorizontal.Esquerda,
                new Trecho("Emissão: " + DataHora(_Model.DataHoraEmissao), _Normal),
                via != null ? new Trecho(" - " + via, _Negrito) : null));

            if (!Contingencia && !string.IsNullOrWhiteSpace(_Model.ProtocoloNumero))
            {
                p.Adicionar(Campo("Protocolo de autorização:", _Model.ProtocoloNumero, _Negrito, _Normal));
                p.Adicionar(Campo("Data de autorização:", DataHora(_Model.ProtocoloDataHora), _Negrito, _Normal));
            }

            return p;
        }

        /// <summary>
        /// Divisão VIII - mensagens fiscais: infAdFisco, mensagens da SEFAZ e aviso de homologação.
        /// </summary>
        private ItemLayout DivisaoVIII()
        {
            var p = new PilhaLayout();

            if (!string.IsNullOrWhiteSpace(_Model.InformacoesAdicionaisFisco))
                p.Adicionar(new TextoLayout(_Model.InformacoesAdicionaisFisco.Trim(), _Pequena));

            if (_Opcoes.ExibirMensagensSefaz)
            {
                foreach (var msg in _Model.MensagensSefaz.Where(x => !string.IsNullOrWhiteSpace(x.Mensagem)))
                    p.Adicionar(new TextoLayout(msg.ToString(), _Pequena));
            }

            if (_Model.TipoAmbiente == 2)
                p.Adicionar(new TextoLayout(TextoHomologacao, _Negrito, AlinhamentoHorizontal.Centro));

            return p.Itens.Count > 0 ? p : null;
        }

        /// <summary>
        /// Divisão IX - mensagem de interesse do contribuinte (infCpl) e tributos da Lei 12.741/2012.
        /// </summary>
        private ItemLayout DivisaoIX()
        {
            var p = new PilhaLayout();

            if (!string.IsNullOrWhiteSpace(_Model.InformacoesComplementares))
                p.Adicionar(new TextoLayout(_Model.InformacoesComplementares.Trim().Replace(";", "\n"), _Pequena));

            // Facultativo no Tipo 2 (item 3.1.10.1): impresso só quando há valor.
            if (_Model.DeveImprimirValorAproximadoTributos && _Model.CalculoImposto.ValorAproximadoTributos > 0)
                p.Adicionar(new TextoLayout($"Tributos totais incidentes (Lei Federal 12.741/2012): R$ {Moeda(_Model.CalculoImposto.ValorAproximadoTributos)}", _Pequena));

            return p.Itens.Count > 0 ? p : null;
        }
    }
}
