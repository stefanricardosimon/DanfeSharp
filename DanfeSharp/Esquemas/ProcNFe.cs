using System;
using System.Collections.Generic;
using System.Xml;
using System.Xml.Serialization;

namespace DanfeSharp.Esquemas.NFe
{
    /// <summary>
    /// NF-e processada
    /// </summary>
    [XmlType(Namespace = Namespaces.NFe)]
    [XmlRoot("nfeProc", Namespace = Namespaces.NFe, IsNullable = false)]
    public class ProcNFe
    {
        public NFe NFe { get; set; }

        public ProtNFe protNFe { get; set; }

        [XmlAttribute]
        public string versao { get; set; }
    }


    /// <summary>
    /// Identificação do Ambiente
    /// </summary>
    [Serializable]
    [XmlType(Namespace = Namespaces.NFe)]
    public enum TAmb
    {
        [XmlEnum("1")]
        Producao = 1,

        [XmlEnum("2")]
        Homologacao = 2,
    }

    /// <summary>
    /// Dados do protocolo de status
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public class InfProt
    {

        /// <summary>
        /// Identificação do Ambiente
        /// </summary>
        public TAmb tpAmb { get; set; }

        public string verAplic { get; set; }
        public string chNFe { get; set; }

        public DateTimeOffsetIso8601 dhRecbto { get; set; }

        public string nProt { get; set; }

        /// <summary>
        /// Digest Value da NF-e processada.
        /// </summary>
        public string digVal { get; set; }

        public int cStat { get; set; }
        public string xMotivo { get; set; }

        /// <summary>
        /// Elementos do infProt sem mapeamento próprio. Inclui a sequência PR13 (cMsg e xMsg) com as mensagens da
        /// SEFAZ para o emissor (NT 2018.005 e NT 2026.002), mantida aqui para preservar a ordem dos pares.
        /// Use <see cref="ObterMensagens"/> para lê-las.
        /// </summary>
        [XmlAnyElement]
        public List<XmlElement> DemaisElementos { get; set; }

        /// <summary>
        /// Lê as mensagens da SEFAZ (sequência PR13) na ordem do XML. O cMsg é opcional e o xMsg obrigatório.
        /// </summary>
        public List<KeyValuePair<string, string>> ObterMensagens()
        {
            var mensagens = new List<KeyValuePair<string, string>>();
            string codigo = null;

            foreach (var e in DemaisElementos)
            {
                if (e.LocalName == "cMsg")
                {
                    codigo = e.InnerText;
                }
                else if (e.LocalName == "xMsg")
                {
                    mensagens.Add(new KeyValuePair<string, string>(codigo, e.InnerText));
                    codigo = null;
                }
            }

            return mensagens;
        }

        [XmlAttribute(DataType = "ID")]
        public string Id { get; set; }

        public InfProt()
        {
            DemaisElementos = new List<XmlElement>();
        }
    }


    /// <summary>
    /// Tipo Protocolo de status resultado do processamento da NF-e<
    /// </summary>
    [Serializable]
    [XmlType(Namespace = Namespaces.NFe)]
    public partial class ProtNFe
    {
        public InfProt infProt { get; set; }

        [XmlAttribute]
        public string versao { get; set; }
    }



    [Serializable]
    [XmlType(Namespace = Namespaces.NFe)]
    public class NFe
    {
        public InfNFe infNFe { get; set; }

        /// <summary>
        /// Informações suplementares da NF-e (QR Code e URL de consulta pela chave de acesso).
        /// </summary>
        public InfNFeSupl infNFeSupl { get; set; }
    }

    /// <summary>
    /// Informações suplementares da Nota Fiscal (grupo ZX01), usadas pelo DANFE NFC-e e pelo DANFE Simplificado Tipo 2.
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public class InfNFeSupl
    {
        /// <summary>
        /// Texto com o QR Code impresso no documento auxiliar (ZX02).
        /// </summary>
        public string qrCode { get; set; }

        /// <summary>
        /// URL de consulta pela chave de acesso (ZX03).
        /// </summary>
        public string urlChave { get; set; }
    }

    /// <summary>
    /// Grupo de informações de pagamento (YA01).
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public class Pagamento
    {
        /// <summary>
        /// Detalhamento do pagamento (leiaute 4.00).
        /// </summary>
        [XmlElement("detPag")]
        public List<DetalhePagamento> detPag { get; set; }

        /// <summary>
        /// Valor do troco (YA09).
        /// </summary>
        public double? vTroco { get; set; }

        /// <summary>
        /// Meio de pagamento no leiaute 3.10, em que o grupo pag não possui o detPag.
        /// </summary>
        public string tPag { get; set; }

        /// <summary>
        /// Valor do pagamento no leiaute 3.10, em que o grupo pag não possui o detPag.
        /// </summary>
        public double? vPag { get; set; }

        public Pagamento()
        {
            detPag = new List<DetalhePagamento>();
        }
    }

    /// <summary>
    /// Detalhamento do pagamento (YA01a).
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public class DetalhePagamento
    {
        /// <summary>
        /// Indicador da forma de pagamento: 0 = à vista; 1 = a prazo.
        /// </summary>
        public string indPag { get; set; }

        /// <summary>
        /// Meio de pagamento (YA02).
        /// </summary>
        public string tPag { get; set; }

        /// <summary>
        /// Descrição do meio de pagamento, informada quando tPag = 99 (YA02a).
        /// </summary>
        public string xPag { get; set; }

        /// <summary>
        /// Valor do pagamento (YA03).
        /// </summary>
        public double vPag { get; set; }
    }


    [Serializable]
    [XmlType(Namespace = Namespaces.NFe)]
    public class Endereco
    {
        /// <summary>
        /// Logradouro
        /// </summary>
        public string xLgr { get; set; }

        /// <summary>
        /// Número
        /// </summary>
        public string nro { get; set; }

        /// <summary>
        /// Complemento
        /// </summary>
        public string xCpl { get; set; }

        /// <summary>
        /// Bairro
        /// </summary>
        public string xBairro { get; set; }

        /// <summary>
        /// Código do município 
        /// </summary>
        public string cMun { get; set; }

        /// <summary>
        /// Nome do município
        /// </summary>
        public string xMun { get; set; }

        /// <summary>
        /// Sigla da UF
        /// </summary>
        public string UF { get; set; }

        /// <summary>
        /// Código do CEP
        /// </summary>
        public string CEP { get; set; }

        /// <summary>
        /// Telefone
        /// </summary>
        public string fone { get; set; }
    }

    /// <summary>
    /// Nota Técnica 2018.005
    /// </summary>
    [Serializable]
    [XmlType(Namespace = Namespaces.NFe)]
    public class LocalEntregaRetirada : Endereco
    {
        public string CNPJ { get; set; }
        public string CPF { get; set; }

        /// <summary>
        /// Razão Social ou Nome do Expedidor/Recebedor
        /// </summary>
        public string xNome { get; set; }

        /// <summary>
        /// Inscrição Estadual do Estabelecimento Expedidor/Recebedor
        /// </summary>
        public string IE { get; set; }
    }


    public class Empresa
    {
        public string CNPJ { get; set; }
        public string CPF { get; set; }
        public string xNome { get; set; }
        public string IE { get; set; }
        public string IEST { get; set; }
        public string email { get; set; }

        [XmlIgnore]
        public virtual Endereco Endereco { get; set; }
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class Destinatario : Empresa
    {
        public string ISUF { get; set; }

        /// <summary>
        /// Identificação do destinatário no caso de comprador estrangeiro.
        /// </summary>
        public string idEstrangeiro { get; set; }
        //public string email;

        [XmlElement("enderDest")]
        public override Endereco Endereco { get; set; }
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class Emitente : Empresa
    {
        public string xFant { get; set; }
        public string IM { get; set; }
        public string CNAE { get; set; }

        [XmlElement("enderEmit")]
        public override Endereco Endereco { get; set; }

        /// <summary>
        /// Código de Regime Tributário
        /// </summary>
        public string CRT { get; set; }
    }


    /// <summary>
    /// Dados dos produtos e serviços da NF-e
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class Produto
    {
        public string cProd { get; set; }
        public string cEAN { get; set; }
        public string xProd { get; set; }
        public string NCM { get; set; }
        public string EXTIPI { get; set; }
        public int CFOP { get; set; }
        public string uCom { get; set; }
        public double qCom { get; set; }
        public double vUnCom { get; set; }
        public double vProd { get; set; }
        public string cEANTrib { get; set; }
        public string uTrib { get; set; }
        public double qTrib { get; set; }
        public double vUnTrib { get; set; }
        public string vFrete { get; set; }        
        public string vSeg { get; set; }
        public string vDesc { get; set; }
        public string vOutro { get; set; }

        /// <summary>
        /// Indica se o valor do item compõe o total da NF-e: 0 = não compõe; 1 = compõe (I17b).
        /// </summary>
        public string indTot { get; set; }

        public string xPed { get; set; }
        public string nItemPed { get; set; }
        public string nFCI { get; set; }
    }


    [Serializable]
    [XmlTypeAttribute(AnonymousType = true, Namespace = Namespaces.NFe)]
    public class ImpostoICMS
    {
        public string orig { get; set; }
        public string CST { get; set; }
        public string CSOSN { get; set; }
        public double? vBC { get; set; }
        public double? pICMS { get; set; }
        public double? vICMS { get; set; }
    }

    public class ImpostoICMS00 : ImpostoICMS { }
    public class ImpostoICMS10 : ImpostoICMS { }
    public class ImpostoICMS20 : ImpostoICMS { }
    public class ImpostoICMS30 : ImpostoICMS { }
    public class ImpostoICMS40 : ImpostoICMS { }
    public class ImpostoICMS51 : ImpostoICMS { }
    public class ImpostoICMS60 : ImpostoICMS { }
    public class ImpostoICMS70 : ImpostoICMS { }
    public class ImpostoICMS90 : ImpostoICMS { }
    public class ImpostoICMSPart : ImpostoICMS { }
    public class ImpostoICMSSN101 : ImpostoICMS { }
    public class ImpostoICMSSN102 : ImpostoICMS { }
    public class ImpostoICMSSN201 : ImpostoICMS { }
    public class ImpostoICMSSN202 : ImpostoICMS { }
    public class ImpostoICMSSN500 : ImpostoICMS { }
    public class ImpostoICMSSN900 : ImpostoICMS { }
    public class ImpostoICMSST : ImpostoICMS { }
    
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class ProdutoICMS
    {

        [XmlElement("ICMS00", typeof(ImpostoICMS00))]
        [XmlElement("ICMS10", typeof(ImpostoICMS10))]
        [XmlElement("ICMS20", typeof(ImpostoICMS20))]
        [XmlElement("ICMS30", typeof(ImpostoICMS30))]
        [XmlElement("ICMS40", typeof(ImpostoICMS40))]
        [XmlElement("ICMS51", typeof(ImpostoICMS51))]
        [XmlElement("ICMS60", typeof(ImpostoICMS60))]
        [XmlElement("ICMS70", typeof(ImpostoICMS70))]
        [XmlElement("ICMS90", typeof(ImpostoICMS90))]
        [XmlElement("ICMSPart", typeof(ImpostoICMSPart))]
        [XmlElement("ICMSSN101", typeof(ImpostoICMSSN101))]
        [XmlElement("ICMSSN102", typeof(ImpostoICMSSN102))]
        [XmlElement("ICMSSN201", typeof(ImpostoICMSSN201))]
        [XmlElement("ICMSSN202", typeof(ImpostoICMSSN202))]
        [XmlElement("ICMSSN500", typeof(ImpostoICMSSN500))]
        [XmlElement("ICMSSN900", typeof(ImpostoICMSSN900))]
        [XmlElement("ICMSST", typeof(ImpostoICMSST))]
        public ImpostoICMS ICMS;
    }


    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class ProdutoIPI
    {
        public string clEnq { get; set; }
        public string CNPJProd { get; set; }
        public string cSelo { get; set; }
        public string qSelo { get; set; }
        public string cEnq { get; set; }
        public IPITrib IPITrib { get; set; }
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class IPITrib
    {
        public string CST { get; set; }
        public double? pIPI { get; set; }
        public double? qUnid { get; set; }
        public double? vBC { get; set; }
        public double? vUnid { get; set; }
        public double? vIPI { get; set; }
    }

    /// <summary>
    /// Tributos incidentes nos produtos ou serviços da NF-e
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class ProdutoImposto
    {
        public string vTotTrib { get; set; }
        public ProdutoICMS ICMS { get; set; }
        public ProdutoIPI IPI { get; set; }

        /// <summary>
        /// Informações do Imposto Seletivo (UB01). NT 2025.002
        /// </summary>
        public ImpostoSeletivo IS { get; set; }

        /// <summary>
        /// Informações do IBS e da CBS (UB12). NT 2025.002
        /// </summary>
        public ImpostoIBSCBS IBSCBS { get; set; }
    }

    /// <summary>
    /// Imposto Seletivo do item (UB01). A NT 2026.013 moveu os valores para o grupo gIS (UB04); no leiaute da
    /// NT 2025.002 eles ficavam diretamente no grupo IS. Os dois são lidos, veja <see cref="Valores"/>.
    /// </summary>
    [Serializable]
    [XmlType(Namespace = Namespaces.NFe)]
    public partial class ImpostoSeletivo : ValoresImpostoSeletivo
    {
        public string CSTIS { get; set; }
        public string cClassTribIS { get; set; }
        public ValoresImpostoSeletivo gIS { get; set; }

        /// <summary>
        /// Valores do imposto, do grupo gIS quando informado ou do leiaute anterior.
        /// </summary>
        [XmlIgnore]
        public ValoresImpostoSeletivo Valores => gIS ?? this;
    }

    /// <summary>
    /// Base, alíquotas e valor do Imposto Seletivo (UB05 a UB11).
    /// </summary>
    [Serializable]
    [XmlType(Namespace = Namespaces.NFe)]
    public partial class ValoresImpostoSeletivo
    {
        public double? vBCIS { get; set; }

        /// <summary>
        /// Alíquota ad valorem, em percentual (UB06).
        /// </summary>
        public double? pIS { get; set; }

        /// <summary>
        /// Alíquota específica por unidade de medida (UB07).
        /// </summary>
        public double? adRemIS { get; set; }

        /// <summary>
        /// Nome anterior da tag adRemIS (UB07).
        /// </summary>
        public double? pISEspec { get; set; }

        public string uTrib { get; set; }
        public double? qTrib { get; set; }
        public double? vIS { get; set; }
    }

    /// <summary>
    /// IBS e CBS do item (UB12). NT 2025.002
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class ImpostoIBSCBS
    {
        public string CST { get; set; }
        public string cClassTrib { get; set; }
        public GrupoIBSCBS gIBSCBS { get; set; }

        /// <summary>
        /// Tributação monofásica (UB84).
        /// </summary>
        public GrupoIBSCBSMono gIBSCBSMono { get; set; }
    }

    /// <summary>
    /// IBS e CBS do item em operações com tributação monofásica (UB84). A NT 2025.002 passou a separar os tributos e as
    /// modalidades ad rem e ad valorem em grupos próprios; antes, um único grupo ad rem reunia o IBS e a CBS, com
    /// gMonoPadrao e gMonoReten diretamente aqui. Os dois leiautes são lidos.
    /// </summary>
    [Serializable]
    [XmlType(Namespace = Namespaces.NFe)]
    public partial class GrupoIBSCBSMono : GrupoMonofasia
    {
        public GrupoMonofasia gIBSMonoAdRem { get; set; }
        public GrupoMonofasia gIBSMonoAdValorem { get; set; }
        public GrupoMonofasia gCBSMonoAdRem { get; set; }
        public GrupoMonofasia gCBSMonoAdValorem { get; set; }

        /// <summary>
        /// Total do IBS monofásico do item (UB105a): próprio mais o sujeito a retenção.
        /// </summary>
        public double? vTotIBSMonoItem { get; set; }

        /// <summary>
        /// Total da CBS monofásica do item (UB105b): própria mais a sujeita a retenção.
        /// </summary>
        public double? vTotCBSMonoItem { get; set; }
    }

    [Serializable]
    [XmlType(Namespace = Namespaces.NFe)]
    public partial class GrupoMonofasia
    {
        public MonofasiaPadrao gMonoPadrao { get; set; }
        public MonofasiaRetencao gMonoReten { get; set; }
        public MonofasiaRetidaAnteriormente gMonoRet { get; set; }
    }

    /// <summary>
    /// Tributação monofásica padrão. Na modalidade ad rem a base é a quantidade (qBCMono); na ad valorem, o valor (vBCMono).
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class MonofasiaPadrao
    {
        public double? qBCMono { get; set; }
        public double? vBCMono { get; set; }
        public double? adRemIBS { get; set; }
        public double? adRemCBS { get; set; }
        public double? pAliqMonoUF { get; set; }
        public double? vIBSMonoUF { get; set; }
        public double? pAliqMonoMun { get; set; }
        public double? vIBSMonoMun { get; set; }
        public double? pAliqMonoCBS { get; set; }
        public double? vIBSMono { get; set; }
        public double? vCBSMono { get; set; }
    }

    /// <summary>
    /// Tributação monofásica sujeita a retenção.
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class MonofasiaRetencao
    {
        public double? qBCMonoReten { get; set; }
        public double? vBCMonoReten { get; set; }
        public double? adRemIBSReten { get; set; }
        public double? adRemCBSReten { get; set; }
        public double? pAliqMonoReten { get; set; }
        public double? vIBSMonoReten { get; set; }
        public double? vCBSMonoReten { get; set; }
    }

    /// <summary>
    /// Tributação monofásica retida anteriormente. O imposto já foi recolhido e não compõe o total do item.
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class MonofasiaRetidaAnteriormente
    {
        public double? qBCMonoRet { get; set; }
        public double? adRemIBSRet { get; set; }
        public double? adRemCBSRet { get; set; }
        public double? vIBSMonoRet { get; set; }
        public double? vCBSMonoRet { get; set; }
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class GrupoIBSCBS
    {
        public double? vBC { get; set; }
        public GrupoIBSUF gIBSUF { get; set; }
        public GrupoIBSMun gIBSMun { get; set; }
        public double? vIBS { get; set; }
        public GrupoCBS gCBS { get; set; }
    }

    /// <summary>
    /// Grupo de redução de alíquota (gRed). Quando informado, o DANFE exibe a alíquota efetiva.
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class ReducaoAliquota
    {
        public double? pRedAliq { get; set; }
        public double? pAliqEfet { get; set; }
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class GrupoIBSUF
    {
        public double? pIBSUF { get; set; }
        public ReducaoAliquota gRed { get; set; }
        public double? vIBSUF { get; set; }
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class GrupoIBSMun
    {
        public double? pIBSMun { get; set; }
        public ReducaoAliquota gRed { get; set; }
        public double? vIBSMun { get; set; }
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class GrupoCBS
    {
        public double? pCBS { get; set; }
        public ReducaoAliquota gRed { get; set; }
        public double? vCBS { get; set; }
    }

    /// <summary>
    /// Dados dos detalhes da NF-e
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public class Detalhe
    {
        public Produto prod { get; set; }      
        public ProdutoImposto imposto { get; set; }
        public string infAdProd { get; set; }

        [XmlAttribute]
        public string nItem { get; set; }
    }
    

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class Duplicata
    {
        public string nDup { get; set; }
        public DateTime? dVenc { get; set; }
        public double? vDup { get; set; }
    }


    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class Fatura
    {
        public string nFat { get; set; }
        public string vOrig { get; set; }
        public string vDesc { get; set; }
        public string vLiq { get; set; }
    }



    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class Cobranca
    {
        public Fatura fat { get; set; }

        [XmlElement("dup")]
        public List<Duplicata> dup { get; set; }

        public Cobranca()
        {
            dup = new List<Duplicata>();
        }
    }


    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class ObsCont
    {
        public string xTexto { get; set; }

        [XmlAttribute]
        public string xCampo { get; set; }
    }



    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class ObsFisco
    {
        public string xTexto { get; set; }

        [XmlAttribute]
        public string xCampo { get; set; }
    }


    /// <summary>
    /// Informações adicionais da NF-e
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class InfAdic
    {
        public string infAdFisco { get; set; }
        public string infCpl { get; set; }

        [XmlElement("obsCont")]
        public List<ObsCont> obsCont { get; set; }

        [XmlElement("obsFisco")]
        public List<ObsFisco> obsFisco { get; set; }

        public InfAdic()
        {
            obsCont = new List<ObsCont>();
            obsFisco = new List<ObsFisco>();
        }

    }


    /// <summary>
    /// Grupo de Valores Totais referentes ao ICMS
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class ICMSTotal
    {
        /// <summary>
        /// Base de Cálculo do ICMS 
        /// </summary>
        public double vBC { get; set; }

        /// <summary>
        /// Valor Total do ICMS 
        /// </summary>
        public double vICMS { get; set; }

        /// <summary>
        /// Valor total do ICMS Interestadual para a UF de destino
        /// </summary>
        public double? vICMSUFDest { get; set; }

        /// <summary>
        /// Valor total do ICMS Interestadual para a UF do remetente
        /// </summary>
        public double? vICMSUFRemet { get; set; }

        /// <summary>
        /// Valor total do ICMS relativo Fundo de Combate à Pobreza(FCP) da UF de destino
        /// </summary>
        public double? vFCPUFDest { get; set; }

        /// <summary>
        /// Base de Cálculo do ICMS ST 
        /// </summary>
        public double vBCST { get; set; }

        /// <summary>
        /// Valor Total do ICMS ST 
        /// </summary>
        public double vST { get; set; }

        /// <summary>
        /// Valor Total dos produtos e serviços
        /// </summary>
        public double vProd { get; set; }

        /// <summary>
        /// Valor Total do Frete 
        /// </summary>
        public double vFrete { get; set; }

        /// <summary>
        /// Valor Total do Seguro
        /// </summary>
        public double vSeg { get; set; }

        /// <summary>
        /// Valor Total do Desconto
        /// </summary>
        public double vDesc { get; set; }

        /// <summary>
        /// Valor Total do II 
        /// </summary>
        public double vII { get; set; }

        /// <summary>
        /// Valor Total do IPI 
        /// </summary>
        public double vIPI { get; set; }

        /// <summary>
        /// Valor do PIS 
        /// </summary>
        public double vPIS { get; set; }

        /// <summary>
        /// Valor do COFINS 
        /// </summary>
        public double vCOFINS { get; set; }

        /// <summary>
        /// Outras Despesas acessórias 
        /// </summary>
        public double vOutro { get; set; }

        /// <summary>
        /// Valor Total da NF-e 
        /// </summary>
        public double vNF { get; set; }


        public double? vTotTrib { get; set; }

        /// <summary>
        /// Valor total do FCP (W04h)
        /// </summary>
        public double? vFCP { get; set; }

        /// <summary>
        /// Valor total do FCP retido por substituição tributária (W06a)
        /// </summary>
        public double? vFCPST { get; set; }

        /// <summary>
        /// Quantidade tributada do ICMS monofásico próprio (W06b.1)
        /// </summary>
        public double? qBCMono { get; set; }

        /// <summary>
        /// Valor total do ICMS monofásico próprio (W06c)
        /// </summary>
        public double? vICMSMono { get; set; }

        /// <summary>
        /// Quantidade tributada do ICMS monofásico sujeito a retenção (W06c.1)
        /// </summary>
        public double? qBCMonoReten { get; set; }

        /// <summary>
        /// Valor total do ICMS monofásico sujeito a retenção (W06d)
        /// </summary>
        public double? vICMSMonoReten { get; set; }
    }

    /// <summary>
    /// Total do Imposto Seletivo (W31). NT 2025.002
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class ISTotal
    {
        public double? vIS { get; set; }
    }

    /// <summary>
    /// Totais do IBS e da CBS (W34). NT 2025.002
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class IBSCBSTotal
    {
        public double? vBCIBSCBS { get; set; }
        public TotalIBS gIBS { get; set; }
        public TotalCBS gCBS { get; set; }
        public TotalMonofasia gMono { get; set; }
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class TotalIBS
    {
        public TotalIBSUF gIBSUF { get; set; }
        public TotalIBSMun gIBSMun { get; set; }
        public double? vIBS { get; set; }
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class TotalIBSUF
    {
        public double? vIBSUF { get; set; }
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class TotalIBSMun
    {
        public double? vIBSMun { get; set; }
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class TotalCBS
    {
        public double? vCBS { get; set; }
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class TotalMonofasia
    {
        public double? vIBSMono { get; set; }
        public double? vCBSMono { get; set; }
        public double? vIBSMonoReten { get; set; }
        public double? vCBSMonoReten { get; set; }
    }

    /// <summary>
    /// Totais referentes ao ISSQN
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class ISSQNTotal
    {
        public double? vServ { get; set; }
        public double? vBC { get; set; }
        public double? vISS { get; set; }
        public double? vPIS { get; set; }
        public double? vCOFINS { get; set; }
    }


    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class Total
    {
        public ICMSTotal ICMSTot { get; set; }
        public ISSQNTotal ISSQNtot { get; set; }
        public ISTotal ISTot { get; set; }
        public IBSCBSTotal IBSCBSTot { get; set; }

        /// <summary>
        /// Valor total da NF-e com IBS, CBS e IS (W60).
        /// </summary>
        public double? vNFTot { get; set; }
    }


    /// <summary>
    /// Modalidade do frete
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public enum ModalidadeFrete
    {

        [XmlEnum("0")]
        PorContaRemetente = 0,

        [XmlEnum("1")]
        PorContaDestinatario = 1,

        [XmlEnum("2")]
        PorContaTerceiros = 2,

        [XmlEnum("3")]
        ProprioContaRemetente = 3,

        [XmlEnum("4")]
        ProprioContaDestinatario = 4,

        [XmlEnum("9")]
        SemTransporte = 9,
    }


    /// <summary>
    /// Dados do transportador
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class Transportador
    {
        public string CNPJ { get; set; }
        public string CPF { get; set; }
        public string xNome { get; set; }
        public string IE { get; set; }
        public string xEnder { get; set; }
        public string xMun { get; set; }
        public string UF { get; set; }
    }


    [Serializable]
    [XmlType(Namespace = Namespaces.NFe)]
    public partial class Veiculo
    {
        public string placa { get; set; }
        public string UF { get; set; }
        public string RNTC { get; set; }
    }



    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class Volume
    {
        public double? qVol { get; set; }
        public string esp { get; set; }
        public string marca { get; set; }
        public string nVol { get; set; }
        public double? pesoL { get; set; }
        public double? pesoB { get; set; }
    }


    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class Transporte
    {
        public ModalidadeFrete modFrete { get; set; }
        public Transportador transporta { get; set; }

        public string balsa { get; set; }
        public string vagao { get; set; }

        public Veiculo reboque { get; set; }
        public Veiculo veicTransp { get; set; }

        [XmlElement("vol")]
        public List<Volume> vol { get; set; }

        public Transporte()
        {
            vol = new List<Volume>();
        }
    }



    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class InfNFe
    {
        public Identificacao ide { get; set; }
        public Emitente emit { get; set; }
        public Destinatario dest { get; set; }

        /// <summary>
        /// Identificação do Local de retirada 
        /// </summary>
        public LocalEntregaRetirada retirada { get; set; }

        /// <summary>
        /// Identificação do Local de entrega 
        /// </summary>
        public LocalEntregaRetirada entrega { get; set; }


        [XmlElement("det")]
        public List<Detalhe> det { get; set; }
     
        public Total total { get; set; }
        public Transporte transp { get; set; }
        public Cobranca cobr { get; set; }

        /// <summary>
        /// Informações de pagamento. No leiaute 4.00 há um único grupo com vários detPag; no 3.10 o grupo se repete.
        /// </summary>
        [XmlElement("pag")]
        public List<Pagamento> pag { get; set; }

        public InfAdic infAdic { get; set; }
        [XmlAttribute]
        public string versao { get; set; }

        /// <summary>
        /// Informação adicional de compra
        /// </summary>
        public InfCompra compra { get; set; }

        [XmlAttribute(DataType = "ID")]
        public string Id { get; set; }

        public InfNFe()
        {
            det = new List<Detalhe>();
            pag = new List<Pagamento>();
        }

        [XmlIgnore]
        public Versao Versao
        {
            get
            {
                return Versao.Parse(versao);
            }
        }
    }

    /// <summary>
    /// Informações de Compras
    /// </summary>
    [XmlTypeAttribute(AnonymousType = true, Namespace = "http://www.portalfiscal.inf.br/nfe")]
    public partial class InfCompra
    {

        /// <summary>
        /// Nota de Empenho
        /// </summary>
        public string xNEmp { get; set; }

        /// <summary>
        /// Pedido
        /// </summary>
        public string xPed { get; set; }

        /// <summary>
        /// Contrato
        /// </summary>
        public string xCont { get; set; }
    }

    /// <summary>
    /// Forma de emissão da NF-e
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = "http://www.portalfiscal.inf.br/nfe")]
    public enum FormaEmissao
    {

        [XmlEnum("1")]
        Normal = 1,

        [XmlEnum("2")]
        ContingenciaFS = 2,

        [XmlEnum("3")]
        ContingenciaSCAN = 3,

        [XmlEnum("4")]
        ContingenciaDPEC = 4,

        [XmlEnum("5")]
        ContingenciaFSDA = 5,

        [XmlEnum("6")]
        ContingenciaSVCAN = 6,

        [XmlEnum("7")]
        ContingenciaSVCRS = 7,

        [XmlEnum("9")]
        ContingenciaOffLineNFCe = 9,
    }

    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public partial class Identificacao
    {

        public string natOp { get; set; }

        /// <summary>
        /// Código do modelo do Documento Fiscal. 55 = NF-e; 65 = NFC-e.
        /// </summary>
        public int mod { get; set; }

        public short serie { get; set; }
        public int nNF { get; set; }
        public DateTime? dEmi { get; set; }


        #region DataHora Emissão e Saída v2-

        /// <summary>
        /// Data de Saída/Entrada, NFe2
        /// </summary>
        public DateTime? dSaiEnt { get; set; }

        /// <summary>
        /// Hora de Saída/Entrada, NFe2
        /// </summary>
        public string hSaiEnt { get; set; }

        #endregion

        #region DataHora Emissão e Saída v3+

        /// <summary>
        /// Data e Hora de Emissão, NFe v3
        /// </summary>
        public DateTimeOffsetIso8601? dhEmi { get; set; }

        /// <summary>
        /// Data e Hora de Saída/Entrada, NFe v3
        /// </summary>
        public DateTimeOffsetIso8601? dhSaiEnt { get; set; }

        #endregion

        public Tipo tpNF { get; set; }

        /// <summary>
        /// Identificador de local de destino da operação: 1 = interna; 2 = interestadual; 3 = com exterior.
        /// </summary>
        public int? idDest { get; set; }

        /// <summary>
        /// Tipo de Impressao (B21): 0 = sem DANFE; 1 = normal retrato; 2 = normal paisagem; 3 = simplificado;
        /// 4 e 5 = DANFE NFC-e; 6 = DANFE Simplificado Tipo 2.
        /// </summary>
        public int tpImp { get; set; }

        /// <summary>
        /// Finalidade de emissão da NF-e: 1 = normal; 2 = complementar; 3 = ajuste; 4 = devolução.
        /// </summary>
        public int? finNFe { get; set; }

        /// <summary>
        /// Indica operação com consumidor final: 0 = normal; 1 = consumidor final.
        /// </summary>
        public int? indFinal { get; set; }

        /// <summary>
        /// Indicador de presença do comprador no momento da operação (B25b). O valor 4 indica operação não
        /// presencial com NFC-e ou NF-e com DANFE Simplificado Tipo 2, com entrega.
        /// </summary>
        public int? indPres { get; set; }

        /// <summary>
        /// Forma de emissão da NF-e
        /// </summary>
        public FormaEmissao tpEmis { get; set; }

        public TAmb tpAmb { get; set; }

        /// <summary>
        /// Data e Hora da entrada em contingência
        /// </summary>
        public DateTimeOffsetIso8601? dhCont { get; set; }

        /// <summary>
        /// Justificativa da entrada em contingência 
        /// </summary>
        public string xJust { get; set; }
               
        /// <summary>
        /// Grupo de informação das NF/NF-e referenciadas
        /// </summary>
        [XmlElementAttribute("NFref")]
        public List<NFReferenciada> NFref { get; set; }

        public Identificacao()
        {
            NFref = new List<NFReferenciada>();
        }
    }

   

    /// <summary>
    /// Tipo do Documento Fiscal
    /// </summary>
    [Serializable]
    [XmlType(AnonymousType = true, Namespace = Namespaces.NFe)]
    public enum Tipo
    {

        [XmlEnum("0")]
        Entrada = 0,
        [XmlEnum("1")]
        Saida = 1,
    }
}
