using System;
using System.Collections.Generic;
using DanfeSharp.Esquemas.NFe;
using DanfeSharp.Graphics;
using DanfeSharp.Modelo;
using static DanfeSharp.Simplificado.ConstrutorComum;

namespace DanfeSharp.Simplificado
{
    /// <summary>
    /// Monta o DANFE Simplificado - Etiqueta conforme as NT 2012/001 e NT 2020.004: fontes de no mínimo 6 pontos,
    /// títulos em negrito e caixa alta, chave de acesso e código de barras no canto superior direito.
    /// </summary>
    internal class ConstrutorEtiqueta
    {
        /// <summary>
        /// Largura útil a partir da qual o título fica à esquerda e o código de barras à direita, na mesma faixa.
        /// </summary>
        private const float LarguraMinimaCabecalhoLadoALado = 85F;

        public const string TextoTitulo = "DANFE SIMPLIFICADO - ETIQUETA";
        public const string TextoHomologacao = "SEM VALOR FISCAL - EMITIDA EM AMBIENTE DE HOMOLOGAÇÃO";
        public const string TextoContingenciaEpec = "EMITIDA EM CONTINGÊNCIA EPEC";

        private readonly DanfeViewModel _Model;
        private readonly DanfeOpcoesSimplificado _Opcoes;
        private readonly Estilo _Estilo;
        private readonly float _LarguraConteudo;

        private readonly Fonte _Titulo;
        private readonly Fonte _Rotulo;
        private readonly Fonte _Valor;
        private readonly Fonte _ValorDestaque;
        private readonly Fonte _Item;
        private readonly Fonte _ItemNegrito;

        public ConstrutorEtiqueta(DanfeViewModel model, DanfeOpcoesSimplificado opcoes, Estilo estilo, float larguraConteudo)
        {
            _Model = model ?? throw new ArgumentNullException(nameof(model));
            _Opcoes = opcoes ?? throw new ArgumentNullException(nameof(opcoes));
            _Estilo = estilo ?? throw new ArgumentNullException(nameof(estilo));
            _LarguraConteudo = larguraConteudo;

            bool estreita = larguraConteudo < 70;
            _Titulo = estilo.CriarFonteNegrito(estreita ? 8.5F : 9F);
            _Rotulo = estilo.CriarFonteNegrito(estreita ? 6.5F : 7F);
            _Valor = estilo.CriarFonteRegular(estreita ? 7F : 8F);
            _ValorDestaque = estilo.CriarFonteNegrito(estreita ? 7.5F : 9F);
            _Item = estilo.CriarFonteRegular(6.5F);
            _ItemNegrito = estilo.CriarFonteNegrito(6.5F);
        }

        private bool ContingenciaEpec => _Model.TipoEmissao == FormaEmissao.ContingenciaDPEC && string.IsNullOrWhiteSpace(_Model.ProtocoloNumero);

        public List<ItemLayout> Montar()
        {
            var itens = new List<ItemLayout>();

            void Separador() => itens.Add(new SeparadorLayout(false, 1.2F));

            itens.Add(Cabecalho());
            Separador();
            itens.Add(Protocolo());
            Separador();
            itens.Add(Emitente());
            Separador();
            itens.Add(Destinatario());

            if (_Opcoes.ExibirValorTotalEtiqueta)
            {
                Separador();
                itens.Add(LinhaValor("VALOR TOTAL DA NOTA R$", Moeda(_Model.CalculoImposto.ValorFinalNota), _Rotulo, _ValorDestaque));
            }

            if (_Opcoes.ExibirItensEtiqueta && _Model.Produtos.Count > 0)
            {
                Separador();
                itens.Add(new TextoLayout("PRODUTOS / SERVIÇOS", _Rotulo));
                itens.Add(CabecalhoItens(_ItemNegrito));
                itens.Add(new EspacoLayout(0.5F));
                // A Etiqueta não discrimina os tributos: os itens levam o preço com tributos, para fechar com o total.
                foreach (var p in _Model.Produtos) itens.Add(Item(p, _Item, true));
            }

            if (_Model.TipoAmbiente == 2)
            {
                Separador();
                itens.Add(new TextoLayout(TextoHomologacao, _Rotulo, AlinhamentoHorizontal.Centro));
            }

            return itens;
        }

        private ItemLayout Cabecalho()
        {
            var chave = new PilhaLayout(
                new TextoLayout("CHAVE DE ACESSO", _Rotulo, AlinhamentoHorizontal.Centro),
                new CodigoBarrasLayout(_Model.ChaveAcesso, _Estilo, 14F),
                new TextoLayout(Formatador.FormatarChaveAcesso(_Model.ChaveAcesso), _Valor, AlinhamentoHorizontal.Centro));

            var tipo = _Model.TipoNF == 0 ? "0 - ENTRADA" : "1 - SAÍDA";

            var dados = new PilhaLayout(
                new TextoLayout(TextoTitulo, _Titulo),
                new EspacoLayout(1),
                Campo("TIPO DE OPERAÇÃO:", tipo, _Rotulo, _Valor),
                Campo("SÉRIE:", _Model.NfSerie.ToString(Formatador.Cultura), _Rotulo, _Valor),
                Campo("NÚMERO:", NumeroNf(_Model.NfNumero), _Rotulo, _Valor),
                Campo("EMISSÃO:", _Model.DataHoraEmissao.HasValue ? _Model.DataHoraEmissao.Value.ToString("dd/MM/yyyy", Formatador.Cultura) : string.Empty, _Rotulo, _Valor));

            // Etiqueta larga: título à esquerda e chave à direita. Estreita: a chave vem primeiro, ocupando o topo.
            if (_LarguraConteudo >= LarguraMinimaCabecalhoLadoALado)
                return new ColunasLayout(Coluna.Proporcional(dados, 1), Coluna.Proporcional(chave, 1.2F)) { Espacamento = 3 };

            return new PilhaLayout(chave, new EspacoLayout(1.5F), dados);
        }

        private ItemLayout Protocolo()
        {
            if (ContingenciaEpec)
            {
                return new PilhaLayout(
                    new TextoLayout(TextoContingenciaEpec, _Rotulo),
                    Campo("PROTOCOLO DO EVENTO EPEC:", _Opcoes.ProtocoloEpec, _Rotulo, _Valor));
            }

            var protocolo = string.IsNullOrWhiteSpace(_Model.ProtocoloNumero)
                ? _Model.ProtocoloAutorizacao
                : $"{_Model.ProtocoloNumero} - {DataHora(_Model.ProtocoloDataHora)}";

            return Campo("PROTOCOLO DE AUTORIZAÇÃO DE USO:", protocolo, _Rotulo, _Valor);
        }

        private ItemLayout Emitente()
        {
            var e = _Model.Emitente;

            return new PilhaLayout(
                new TextoLayout("EMITENTE", _Rotulo),
                new TextoLayout(e.RazaoSocial, _ValorDestaque),
                new TextoLayout(AlinhamentoHorizontal.Esquerda,
                    new Trecho(IsCpf(e.CnpjCpf) ? "CPF: " : "CNPJ: ", _Rotulo), new Trecho(Formatador.FormatarCpfCnpj(e.CnpjCpf) + "   ", _Valor),
                    new Trecho("IE: ", _Rotulo), new Trecho((e.Ie ?? string.Empty) + "   ", _Valor),
                    new Trecho("UF: ", _Rotulo), new Trecho(e.EnderecoUf ?? string.Empty, _Valor)));
        }

        private ItemLayout Destinatario()
        {
            var d = _Model.Destinatario;
            var trechos = new List<Trecho>();

            if (!string.IsNullOrWhiteSpace(d.CnpjCpf))
            {
                trechos.Add(new Trecho(IsCpf(d.CnpjCpf) ? "CPF: " : "CNPJ: ", _Rotulo));
                trechos.Add(new Trecho(Formatador.FormatarCpfCnpj(d.CnpjCpf) + "   ", _Valor));
            }
            else if (!string.IsNullOrWhiteSpace(d.IdEstrangeiro))
            {
                trechos.Add(new Trecho("ID. ESTRANGEIRO: ", _Rotulo));
                trechos.Add(new Trecho(d.IdEstrangeiro.Trim() + "   ", _Valor));
            }

            if (!string.IsNullOrWhiteSpace(d.Ie))
            {
                trechos.Add(new Trecho("IE: ", _Rotulo));
                trechos.Add(new Trecho(d.Ie.Trim() + "   ", _Valor));
            }

            trechos.Add(new Trecho("UF: ", _Rotulo));
            trechos.Add(new Trecho(d.EnderecoUf ?? string.Empty, _Valor));

            return new PilhaLayout(
                new TextoLayout(_Model.TipoNF == 0 ? "REMETENTE" : "DESTINATÁRIO", _Rotulo),
                new TextoLayout(d.RazaoSocial ?? string.Empty, _ValorDestaque),
                new TextoLayout(AlinhamentoHorizontal.Esquerda, trechos.ToArray()));
        }
    }
}
