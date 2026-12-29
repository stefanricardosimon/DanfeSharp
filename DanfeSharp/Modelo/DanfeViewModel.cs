using DanfeSharp.Esquemas.NFe;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace DanfeSharp.Modelo
{
    /// <summary>
    /// Modelo de dados utilizado para o DANFE.
    /// </summary>
    public class DanfeViewModel
    {
        private int _QuantidadeCanhoto;

        /// <summary>
        /// Quantidade de canhotos a serem impressos.
        /// </summary>
        public int QuantidadeCanhotos {
            get => _QuantidadeCanhoto;
            set
            {
                if (value >= 0 && value <= 2)
                    _QuantidadeCanhoto = value;
                else
                    throw new ArgumentOutOfRangeException("A quantidade de canhotos deve de 0 a 2.");
            }
        }

        private float _Margem;

        /// <summary>
        /// Magens horizontais e verticais do DANFE.
        /// </summary>
        public float Margem
        {
            get => _Margem;
            set
            {
                if (value >= 2 && value <= 5)
                    _Margem = value;
                else
                    throw new ArgumentOutOfRangeException("A margem deve ser entre 2 e 5.");
            }
        }

        /// <summary>
        /// <para>Número do Documento Fiscal</para>
        /// <para>Tag nNF</para>
        /// </summary>
        public int NfNumero { get; set; }

        /// <summary>
        /// <para>Série do Documento Fiscal</para>
        /// <para>Tag serie</para>
        /// </summary>
        public int NfSerie { get; set; }

        public Orientacao Orientacao { get; set; }

        /// <summary>
        /// Chave de Acesso
        /// </summary>
        public string ChaveAcesso { get; set; }
                    

        /// <summary>
        /// <para>Descrição da Natureza da Operação</para>
        /// <para>Tag natOp</para>
        /// </summary>
        public string NaturezaOperacao { get; set; }

        /// <summary>
        /// <para>Informações Complementares de interesse do Contribuinte</para>
        /// <para>Tag infCpl</para>
        /// </summary>
        public string InformacoesComplementares { get; set; }

        /// <summary>
        /// <para>Informações adicionais de interesse do Fisco</para>
        /// <para>Tag infAdFisco</para>
        /// </summary>
        public string InformacoesAdicionaisFisco { get; set; }

        /// <summary>
        /// <para>Data e Hora de emissão do Documento Fiscal</para>
        /// <para>Tag dhEmi ou dEmi</para>
        /// </summary>
        public DateTime? DataHoraEmissao { get; set; }

        /// <summary>
        /// <para>Data de Saída ou da Entrada da Mercadoria/Produto</para>
        /// <para>Tag dSaiEnt e dhSaiEnt</para>
        /// </summary>
        public DateTime? DataSaidaEntrada { get; set; }

        /// <summary>
        /// <para>Hora de Saída ou da Entrada da Mercadoria/Produto</para>
        /// <para>Tag dSaiEnt e hSaiEnt</para>
        /// </summary>
        public TimeSpan? HoraSaidaEntrada { get; set; }

        /// <summary>
        /// Dados do Emitente
        /// </summary>
        public EmpresaViewModel Emitente { get; set; }

        /// <summary>
        /// Dados do Destinatário
        /// </summary>
        public EmpresaViewModel Destinatario { get; set; }
        
        /// <summary>
        /// <para>Tipo de Operação - 0-entrada / 1-saída</para>
        /// <para>Tag tpNF</para>
        /// </summary>
        public int TipoNF { get; set; }
        
        /// <summary>
        /// Tipo de emissão
        /// </summary>
        public FormaEmissao TipoEmissao { get; set; }

        /// <summary>
        /// Numero do protocolo com sua data e hora
        /// </summary>
        public string ProtocoloAutorizacao { get; set; }

        /// <summary>
        /// Faturas da Nota Fiscal
        /// </summary>
        public List<DuplicataViewModel> Duplicatas { get; set; }        

        /// <summary>
        /// Dados da Transportadora
        /// </summary>
        public TransportadoraViewModel Transportadora { get; set; }

        /// <summary>
        /// View Model do bloco Cálculo do Imposto
        /// </summary>
        public CalculoImpostoViewModel CalculoImposto { get; set; }

        /// <summary>
        /// Produtos da Nota Fiscal
        /// </summary>
        public List<ProdutoViewModel> Produtos { get; set; }

        /// <summary>
        /// View Model do Bloco Cálculo do Issqn
        /// </summary>
        public CalculoIssqnViewModel CalculoIssqn { get; set; }

        /// <summary>
        /// Tipo de Ambiente
        /// </summary>
        public int TipoAmbiente { get; set; }

        /// <summary>
        /// Código do status da resposta, cStat, do elemento infProt.
        /// </summary>
        public int? CodigoStatusReposta { get; set; }

        /// <summary>
        /// Descrição do status da resposta, xMotivo, do elemento infProt.
        /// </summary>
        public string DescricaoStatusReposta { get; set; }

        /// <summary>
        /// Informações de Notas Fiscais referenciadas que serão levadas no texto adicional.
        /// </summary>
        public List<string> NotasFiscaisReferenciadas { get; set; }

        #region Local Retirada e Entrega

        public LocalEntregaRetiradaViewModel LocalRetirada { get; set; }

        public LocalEntregaRetiradaViewModel LocalEntrega { get; set; }

        #endregion

        #region Informações adicionais de compra

        /// <summary>
        /// Tag xNEmp
        /// </summary>
        public string NotaEmpenho { get; set; }

        /// <summary>
        /// Tag xPed
        /// </summary>
        public string Pedido { get; set; }

        /// <summary>
        /// Tag xCont
        /// </summary>
        public string Contrato { get; set; }

        #endregion


        #region Leiaute

        /// <summary>
        /// Data padrão de início do leiaute da NT 2026.010 (01/12/2026).
        /// </summary>
        public static readonly DateTime DataInicioLayoutReformaTributariaPadrao = new DateTime(2026, 12, 1);

        /// <summary>
        /// Leiaute do DANFE. No modo <see cref="LayoutDanfe.Automatico"/> (padrão), notas emitidas antes de
        /// <see cref="DataInicioLayoutReformaTributaria"/> usam o leiaute anterior, para que a reimpressão de uma nota
        /// antiga mantenha a mesma representação de quando foi emitida.
        /// </summary>
        public LayoutDanfe Layout { get; set; } = LayoutDanfe.Automatico;

        /// <summary>
        /// Data de emissão (inclusive) a partir da qual o modo <see cref="LayoutDanfe.Automatico"/> usa o leiaute da
        /// NT 2026.010. Somente a data é considerada, no fuso horário em que a nota foi emitida.
        /// </summary>
        public DateTime DataInicioLayoutReformaTributaria { get; set; } = DataInicioLayoutReformaTributariaPadrao;

        /// <summary>
        /// Leiaute que será efetivamente usado. Quando <see cref="Layout"/> é <see cref="LayoutDanfe.Automatico"/>,
        /// é decidido pela <see cref="DataHoraEmissao"/>; sem data de emissão, é usado o leiaute da NT 2026.010.
        /// </summary>
        public LayoutDanfe LayoutEfetivo
        {
            get
            {
                if (Layout != LayoutDanfe.Automatico) return Layout;

                if (DataHoraEmissao.HasValue && DataHoraEmissao.Value.Date < DataInicioLayoutReformaTributaria.Date)
                    return LayoutDanfe.Anterior;

                return LayoutDanfe.ReformaTributaria;
            }
        }

        /// <summary>
        /// Indica se o DANFE será gerado no leiaute anterior à NT 2026.010.
        /// </summary>
        public bool IsLayoutAnterior => LayoutEfetivo == LayoutDanfe.Anterior;

        #endregion

        #region Opções de exibição

        /// <summary>
        /// <para>Leiaute da NT 2026.010: exibe a linha facultativa do bloco "Total do ICMS / IPI" com o valor do FCP,
        /// FCP retido por ST, DIFAL na UF de destino e FCP na UF de destino (somente os campos existentes no XML).</para>
        /// <para>Leiaute anterior: exibe os valores do ICMS Interestadual e o Valor Total dos Tributos no bloco Cálculo do Imposto.</para>
        /// </summary>
        public bool ExibirIcmsInterestadual { get; set; } = true;

        /// <summary>
        /// Exibe os valores do PIS e COFINS no bloco Cálculo do Imposto. Só tem efeito no leiaute anterior, pois a
        /// NT 2026.010 retirou o PIS e a COFINS do DANFE.
        /// </summary>
        public bool ExibirPisConfins { get; set; } = true;

        /// <summary>
        /// Exibi o bloco "Informações do local de entrega" quando o elemento "entrega" estiver disponível.
        /// </summary>
        public bool ExibirBlocoLocalEntrega { get; set; } = true;

        /// <summary>
        /// Exibi o bloco "Informações do local de retirada" quando o elemento "retirada" estiver disponível.
        /// </summary>
        public bool ExibirBlocoLocalRetirada { get; set; } = true;

        
        /// <summary>
        /// Exibe o Nome Fantasia, caso disponível, ao invés da Razão Social no quadro identificação do emitente.
        /// </summary>
        public bool PreferirEmitenteNomeFantasia { get; set; } = false;


        #endregion

        #region Contingencia

        public DateTime? ContingenciaDataHora { get; set; }

        public string ContingenciaJustificativa { get; set; }

        #endregion

        #region Formato e DANFE Simplificado

        /// <summary>
        /// <para>Formato do documento auxiliar gerado por <see cref="Danfe"/>. Ao ler o XML, é definido pelo tpImp;
        /// num modelo montado à mão, o padrão é <see cref="FormatoDanfe.Normal"/>.</para>
        /// <para>Pode ser alterado antes da geração para forçar outro formato. As notas técnicas não preveem a
        /// impressão num formato diferente do declarado no tpImp: a responsabilidade fiscal é de quem altera.</para>
        /// </summary>
        public FormatoDanfe Formato { get; set; } = FormatoDanfe.Normal;

        /// <summary>
        /// <para>Modelo do documento fiscal: 55 = NF-e; 65 = NFC-e. Nulo num modelo montado à mão.</para>
        /// <para>Tag mod</para>
        /// </summary>
        public int? ModeloDocumento { get; set; }

        /// <summary>
        /// <para>Tipo de impressão declarado na NF-e, apenas informativo (o que vale para a geração é <see cref="Formato"/>)</para>
        /// <para>Tag tpImp</para>
        /// </summary>
        public int? TipoImpressao { get; set; }

        /// <summary>
        /// <para>Indicador de presença do comprador no momento da operação</para>
        /// <para>Tag indPres</para>
        /// </summary>
        public int? IndicadorPresenca { get; set; }

        /// <summary>
        /// <para>Número do protocolo de autorização de uso</para>
        /// <para>Tag nProt</para>
        /// </summary>
        public string ProtocoloNumero { get; set; }

        /// <summary>
        /// <para>Data e hora da autorização de uso, no horário local da SEFAZ autorizadora</para>
        /// <para>Tag dhRecbto</para>
        /// </summary>
        public DateTime? ProtocoloDataHora { get; set; }

        /// <summary>
        /// Indica se a nota possui protocolo de autorização de uso.
        /// </summary>
        public bool PossuiProtocoloAutorizacao => !string.IsNullOrWhiteSpace(ProtocoloNumero) || !string.IsNullOrWhiteSpace(ProtocoloAutorizacao);

        /// <summary>
        /// Mensagens da SEFAZ para o emissor retornadas no protocolo (tags cMsg e xMsg).
        /// </summary>
        public List<MensagemSefazViewModel> MensagensSefaz { get; set; }

        /// <summary>
        /// Formas de pagamento (grupo detPag).
        /// </summary>
        public List<PagamentoViewModel> Pagamentos { get; set; }

        /// <summary>
        /// <para>Valor do troco</para>
        /// <para>Tag vTroco</para>
        /// </summary>
        public double? ValorTroco { get; set; }

        /// <summary>
        /// <para>Texto do QR Code</para>
        /// <para>Tag qrCode</para>
        /// </summary>
        public string QrCode { get; set; }

        /// <summary>
        /// <para>URL de consulta da NF-e pela chave de acesso</para>
        /// <para>Tag urlChave</para>
        /// </summary>
        public string UrlConsultaChave { get; set; }

        /// <summary>
        /// Indica se a nota foi emitida em contingência off-line (tpEmis = 9) e ainda não possui protocolo de
        /// autorização. Nesse caso o DANFE Simplificado Tipo 2 imprime o aviso "EMITIDA EM CONTINGÊNCIA" e a via do
        /// estabelecimento (NT 2026.003, item 3.1.9).
        /// </summary>
        public bool IsContingenciaOfflinePendente => TipoEmissao == FormaEmissao.ContingenciaOffLineNFCe && !PossuiProtocoloAutorizacao;

        #endregion

        public DanfeViewModel ()
	    {
            QuantidadeCanhotos = 1;
            Margem = 4;
            Orientacao = Orientacao.Retrato;
            CalculoImposto = new CalculoImpostoViewModel();
            Emitente = new EmpresaViewModel();
            Destinatario = new EmpresaViewModel();
            Duplicatas = new List<DuplicataViewModel>();
            Produtos = new List<ProdutoViewModel>();
            Transportadora = new TransportadoraViewModel();
            CalculoIssqn = new CalculoIssqnViewModel();
            NotasFiscaisReferenciadas = new List<string>();
            MensagensSefaz = new List<MensagemSefazViewModel>();
            Pagamentos = new List<PagamentoViewModel>();
        }

        
        public bool MostrarCalculoIssqn { get; set; }
    
                
        /// <summary>
        /// Substitui o ponto e vírgula (;) por uma quebra de linha.
        /// </summary>
        private string BreakLines(string str)
        {
            return str == null ? string.Empty : str.Replace(';', '\n');
        }   
       
        public static DanfeViewModel CreateFromXmlFile(string path)
        {
            return DanfeViewModelCreator.CriarDeArquivoXml(path);
        }

        public static DanfeViewModel CreateFromXmlString(string xml)
        {
            return DanfeViewModelCreator.CreateFromXmlString(xml);
        }

        /// <summary>
        /// Valor total da nota impresso no DANFE normal: com IBS, CBS e IS no leiaute da NT 2026.010 (item 4.11), vNF no anterior.
        /// </summary>
        internal double ValorTotalNotaImpresso => IsLayoutAnterior ? CalculoImposto.ValorTotalNota : CalculoImposto.ValorFinalNota;

        public virtual string TextoRecebimento
        {
            get
            {
                return $"Recebemos de {Emitente.RazaoSocial} os produtos e/ou serviços constantes na Nota Fiscal Eletrônica indicada {(Orientacao == Orientacao.Retrato ? "abaixo" : "ao lado" )}. Emissão: {DataHoraEmissao.Formatar()} Valor Total: R$ {ValorTotalNotaImpresso.Formatar()} Destinatário: {Destinatario.RazaoSocial}";
            }
        }

        public virtual string TextoAdicionalFisco()
        {
            StringBuilder sb = new StringBuilder();

            if (TipoEmissao == FormaEmissao.ContingenciaSVCAN || TipoEmissao == FormaEmissao.ContingenciaSVCRS)
            {
                sb.Append("Contingência ");

                if (TipoEmissao == FormaEmissao.ContingenciaSVCAN)
                    sb.Append("SVC-AN");

                if (TipoEmissao == FormaEmissao.ContingenciaSVCRS)
                    sb.Append("SVC-RS");

                if(ContingenciaDataHora.HasValue)
                {
                    sb.Append($" - {ContingenciaDataHora.FormatarDataHora()}");
                }

                if (!string.IsNullOrWhiteSpace(ContingenciaJustificativa))
                {
                    sb.Append($" - {ContingenciaJustificativa}");
                }

                sb.Append(".");

            }

            return sb.ToString();
        }

        public virtual string TextoAdicional()
        {
            StringBuilder sb = new StringBuilder();
           
            if (!string.IsNullOrEmpty(InformacoesComplementares))
                sb.AppendChaveValor("Inf. Contribuinte", InformacoesComplementares).Replace(";", "\r\n");

            if (!string.IsNullOrEmpty(Destinatario.Email))
            {
                // Adiciona um espaço após a virgula caso necessário, isso facilita a quebra de linha.
                var destEmail = Regex.Replace(Destinatario.Email, @"(?<=\S)([,;])(?=\S)", "$1 ").Trim(new char[] {' ', ',', ';'});
                sb.AppendChaveValor("Email do Destinatário", destEmail);
            }

            if (!string.IsNullOrEmpty(InformacoesAdicionaisFisco))
                sb.AppendChaveValor("Inf. fisco", InformacoesAdicionaisFisco);
            
            if (!string.IsNullOrEmpty(Pedido) && !Utils.StringContemChaveValor(InformacoesComplementares, "Pedido", Pedido))
                sb.AppendChaveValor("Pedido", Pedido);

            if (!string.IsNullOrEmpty(Contrato) && !Utils.StringContemChaveValor(InformacoesComplementares, "Contrato", Contrato))
                sb.AppendChaveValor("Contrato", Contrato);

            if (!string.IsNullOrEmpty(NotaEmpenho))
                sb.AppendChaveValor("Nota de Empenho", NotaEmpenho);


            foreach (var nfref in NotasFiscaisReferenciadas)
            {
                if (sb.Length > 0) sb.Append(" ");
                sb.Append(nfref);
            }


            #region NT 2013.003 Lei da Transparência

            if (DeveImprimirValorAproximadoTributos)
            {
                if (sb.Length > 0) sb.Append("\r\n");
                sb.Append("Valor Aproximado dos Tributos: ");
                sb.Append(CalculoImposto.ValorAproximadoTributos.FormatarMoeda());
            }

            #endregion

            // Manual de Contingência da NF-e: texto obrigatório no DANFE emitido em contingência EPEC.
            if (TipoEmissao == FormaEmissao.ContingenciaDPEC && (InformacoesComplementares ?? "").IndexOf("EPEC", StringComparison.OrdinalIgnoreCase) < 0)
            {
                if (sb.Length > 0) sb.Append("\r\n");
                sb.Append(TextoContingenciaEpec);
            }

            return sb.ToString();
        }

        /// <summary>
        /// Indica se o valor aproximado dos tributos (Lei 12.741/2012) deve ser impresso: existe o valor e as informações
        /// complementares ainda não o trazem.
        /// </summary>
        internal bool DeveImprimirValorAproximadoTributos =>
            CalculoImposto.ValorAproximadoTributos.HasValue && (string.IsNullOrEmpty(InformacoesComplementares) ||
            !Regex.IsMatch(InformacoesComplementares, @"((valor|vlr?\.?)\s+(aprox\.?|aproximado)\s+(dos\s+)?(trib\.?|tributos))|((trib\.?|tributos)\s+(aprox\.?|aproximado))|(tributos\s+totais)|(12\.?741)", RegexOptions.IgnoreCase));

        /// <summary>
        /// Texto impresso no DANFE emitido em contingência EPEC (tpEmis = 4).
        /// </summary>
        public const string TextoContingenciaEpec = "DANFE impresso em contingência - EPEC regularmente recebida pela Receita Federal do Brasil";

        public bool IsRetrato => Orientacao == Orientacao.Retrato;
        public bool IsPaisagem => Orientacao == Orientacao.Paisagem;

    }
}
