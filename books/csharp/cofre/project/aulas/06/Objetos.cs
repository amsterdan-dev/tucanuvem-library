using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.AspNetCore.DataProtection;
using System.Text;

public sealed class Objetos(IDataProtectionProvider provedor) : IAsyncDisposable
{
    readonly string balde = "cofre-" + Guid.NewGuid().ToString("N");
    readonly AmazonS3Client s3 = new("laboratorio", "simulado", new AmazonS3Config {
        ServiceURL = "http://s3:5000", ForcePathStyle = true, AuthenticationRegion = "us-east-1"
    });
    IDataProtector Protecao(Guid id) => provedor.CreateProtector("Cofre.Recibo.v1", id.ToString("N"));
    public Task Abrir() => s3.PutBucketAsync(new PutBucketRequest { BucketName = balde, UseClientRegion = false });
    public Task Gravar(Guid id, string texto) => s3.PutObjectAsync(new PutObjectRequest {
        BucketName = balde, Key = id.ToString("N"), ContentBody = Protecao(id).Protect(texto),
        ContentType = "application/octet-stream"
    });
    public async Task<string> Bruto(Guid id)
    {
        using var resp = await s3.GetObjectAsync(balde, id.ToString("N"));
        using var leitor = new StreamReader(resp.ResponseStream, Encoding.UTF8);
        return await leitor.ReadToEndAsync();
    }
    public async Task<string> Ler(Guid id) => Protecao(id).Unprotect(await Bruto(id));
    public Task Remover(Guid id) => s3.DeleteObjectAsync(balde, id.ToString("N"));
    async Task<List<S3Object>> Listar() =>
        (await s3.ListObjectsV2Async(new ListObjectsV2Request { BucketName = balde })).S3Objects ?? [];
    public async Task<int> Contar() => (await Listar()).Count;

    public async Task<HashSet<Guid>> Identificadores() =>
        (await Listar()).Select(item => Guid.ParseExact(item.Key, "N")).ToHashSet();
    public async ValueTask DisposeAsync()
    {
        foreach (var item in await Listar()) await s3.DeleteObjectAsync(balde, item.Key);
        await s3.DeleteBucketAsync(balde);
        s3.Dispose();
    }
}
