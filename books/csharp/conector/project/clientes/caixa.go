package main

import (
    "context"
    "fmt"
    "os"
    "time"
    antigo "conector.local/antigo"
)

func main() {
    config := antigo.NewConfiguration()
    config.Servers = antigo.ServerConfigurations{{URL: os.Args[1]}}
    cliente := antigo.NewAPIClient(config)
    ctx, encerrar := context.WithTimeout(context.Background(), 5*time.Second)
    defer encerrar()
    dados, _, err := cliente.DefaultAPI.ConsultarFechamento(ctx, 7).Execute()
    if err != nil { panic(err) }
    if dados.Id != 7 { panic("caixa incorreto") }
    fmt.Printf("BRL %d\n", dados.TotalCentavos)
}
