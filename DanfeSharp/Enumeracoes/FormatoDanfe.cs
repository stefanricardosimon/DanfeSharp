namespace DanfeSharp
{
    /// <summary>
    /// Formato do documento auxiliar gerado pela classe <see cref="Danfe"/>. Ao ler o XML, o formato é definido pelo
    /// campo tpImp (B21) da NF-e; ele pode ser alterado no modelo antes da geração, mas imprimir num formato diferente
    /// do declarado no tpImp é responsabilidade de quem altera: as notas técnicas não preveem essa troca.
    /// </summary>
    public enum FormatoDanfe
    {
        /// <summary>
        /// tpImp = 0: a nota declara que não há DANFE. A geração lança exceção até que outro formato seja definido.
        /// </summary>
        SemDanfe = 0,

        /// <summary>
        /// DANFE normal (tpImp = 1 retrato ou 2 paisagem). A orientação é definida por <see cref="Modelo.DanfeViewModel.Orientacao"/>.
        /// </summary>
        Normal = 1,

        /// <summary>
        /// DANFE Simplificado - Etiqueta (tpImp = 3), conforme as NT 2012/001 e NT 2020.004.
        /// </summary>
        SimplificadoEtiqueta = 3,

        /// <summary>
        /// DANFE NFC-e (modelo 65; tpImp = 4 ou 5), conforme o Manual de Padrões do DANFE NFC-e e QR Code.
        /// </summary>
        Nfce = 4,

        /// <summary>
        /// DANFE Simplificado Tipo 2 (tpImp = 6), conforme a NT 2026.003.
        /// </summary>
        SimplificadoTipo2 = 6
    }
}
