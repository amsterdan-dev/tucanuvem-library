public sealed class Registro() : Etapa(13, "2,90", "1,45")
{
    public static string Recuperar(string caminho)
    {
        using var f=File.OpenRead(caminho);
        using var r=new BinaryReader(f);
        int ultimo=0,soma=0;
        while(f.Length-f.Position>=8)
        {
            var seq=r.ReadInt32();
            if(seq!=ultimo+1) throw new InvalidDataException("lacuna");
            soma+=r.ReadInt32();
            ultimo=seq;
        }
        return $"{ultimo},{soma}";
    }

    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        var caminho=Path.GetTempFileName();
        try
        {
            using(var f=new FileStream(caminho,FileMode.Create,FileAccess.Write))
            {
                using var w=new BinaryWriter(f);
                w.Write(1); w.Write(45);
                w.Write(2);
                if(!risco) w.Write(45);
                w.Flush();
                f.Flush(true);
            }
            return Task.FromResult(Recuperar(caminho));
        }
        finally { File.Delete(caminho); }
    }
}
