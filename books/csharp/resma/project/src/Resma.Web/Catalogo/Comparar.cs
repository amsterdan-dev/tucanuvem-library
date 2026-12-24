public static class Comparar
{
    public static string[] Juntar(string[] a, string[] b)
    {
        static double Voto(string[] lista, string item)
        {
            int i = Array.IndexOf(lista, item);
            return i < 0 ? 0 : 1d / (11 + i);
        }
        return a.Union(b).OrderByDescending(x => Voto(a,x) + Voto(b,x))
            .ThenBy(x => x, StringComparer.Ordinal).Take(3).ToArray();
    }

    public static double Reciproca(string[] resposta, params string[] aceitos)
    {
        int i = Array.FindIndex(resposta, x => aceitos.Contains(x));
        return i < 0 ? 0 : 1d / (i + 1);
    }
}
