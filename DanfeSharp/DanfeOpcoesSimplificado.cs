using System;

namespace DanfeSharp
{
    /// <summary>
    /// Opções de impressão do DANFE Simplificado - Etiqueta, do DANFE Simplificado Tipo 2 e do DANFE NFC-e.
    /// São ignoradas no DANFE normal.
    /// </summary>
    public class DanfeOpcoesSimplificado
    {
        /// <summary>
        /// Largura mínima do papel do DANFE Simplificado Tipo 2 (NT 2026.003, item 3.3) e do DANFE NFC-e (Manual, item 3.3), em mm.
        /// </summary>
        public const float LarguraMinimaTipo2 = 56F;

        /// <summary>
        /// Largura mínima do papel do DANFE Simplificado - Etiqueta, em mm (NT 2020.004, item 02.1).
        /// </summary>
        public const float LarguraMinimaEtiqueta = 55F;

        /// <summary>
        /// Margem lateral mínima do DANFE Simplificado Tipo 2, em mm (NT 2026.003, item 3.3).
        /// </summary>
        public const float MargemLateralMinima = 2F;

        /// <summary>
        /// Largura do papel em mm. Se nulo, usa 80 mm no Tipo 2 e na NFC-e (bobina) e 100 mm na Etiqueta.
        /// Para imprimir em A4, use 210.
        /// </summary>
        public float? LarguraPapel { get; set; }

        /// <summary>
        /// Altura do papel em mm. Se nulo, cada via é uma página única com a altura do conteúdo, como na impressão em
        /// bobina. Com altura definida (ex.: 150 numa etiqueta 100 x 150 mm ou 297 no A4), o conteúdo que não couber
        /// continua na página seguinte.
        /// </summary>
        public float? AlturaPapel { get; set; }

        /// <summary>
        /// Margem lateral em mm. O mínimo é 2 mm.
        /// </summary>
        public float MargemLateral { get; set; } = 3F;

        /// <summary>
        /// Margem superior e inferior em mm.
        /// </summary>
        public float MargemVertical { get; set; } = 3F;

        /// <summary>
        /// Posição do QR Code no DANFE Simplificado Tipo 2 e no DANFE NFC-e.
        /// </summary>
        public PosicaoQrCode PosicaoQrCode { get; set; } = PosicaoQrCode.Automatica;

        /// <summary>
        /// Lado do QR Code em mm, incluindo a margem segura (quiet zone). O mínimo é 25 mm (NT 2026.003, item 3.1.6).
        /// </summary>
        public float TamanhoQrCode { get; set; } = 28F;

        /// <summary>
        /// Imprime no DANFE Simplificado Tipo 2 e no DANFE NFC-e as mensagens da SEFAZ retornadas no protocolo (cMsg e xMsg),
        /// permitidas pelo item 2 da NT 2026.003.
        /// </summary>
        public bool ExibirMensagensSefaz { get; set; } = true;

        /// <summary>
        /// Gera o DANFE NFC-e resumido, sem os itens. Só é permitido se a legislação da UF admitir e o consumidor concordar
        /// (Manual do DANFE NFC-e, capítulo 2 e item 3.1.2).
        /// </summary>
        public bool NfceResumido { get; set; } = false;

        /// <summary>
        /// Imprime os itens da nota no DANFE Simplificado - Etiqueta. A NT 2020.004 não os exige.
        /// </summary>
        public bool ExibirItensEtiqueta { get; set; } = false;

        /// <summary>
        /// Imprime o valor total da nota no DANFE Simplificado - Etiqueta. Pode ser suprimido conforme o § 15-A da
        /// cláusula nona do Ajuste SINIEF 07/05 (NT 2020.004 v1.10).
        /// </summary>
        public bool ExibirValorTotalEtiqueta { get; set; } = true;

        /// <summary>
        /// Protocolo de autorização do evento EPEC, impresso no DANFE Simplificado - Etiqueta emitido em contingência
        /// EPEC (tpEmis = 4). O protocolo do evento não faz parte do XML da NF-e e por isso é informado aqui.
        /// </summary>
        public string ProtocoloEpec { get; set; }

        internal void Validar()
        {
            if (LarguraPapel.HasValue && LarguraPapel.Value < LarguraMinimaEtiqueta)
                throw new ArgumentOutOfRangeException(nameof(LarguraPapel), $"A largura do papel deve ser de no mínimo {LarguraMinimaEtiqueta} mm.");

            if (AlturaPapel.HasValue && AlturaPapel.Value < 50)
                throw new ArgumentOutOfRangeException(nameof(AlturaPapel), "A altura do papel deve ser de no mínimo 50 mm.");

            if (MargemLateral < MargemLateralMinima)
                throw new ArgumentOutOfRangeException(nameof(MargemLateral), $"A margem lateral deve ser de no mínimo {MargemLateralMinima} mm.");

            if (MargemVertical < 0)
                throw new ArgumentOutOfRangeException(nameof(MargemVertical));

            if (TamanhoQrCode < 25)
                throw new ArgumentOutOfRangeException(nameof(TamanhoQrCode), "O QR Code deve ter no mínimo 25 mm x 25 mm.");
        }
    }
}
