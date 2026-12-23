# Botão de Alerta

Aplicativo desktop para Windows com um único botão. Ao clicar em **ALERTA**, uma sirene toca em todos os computadores da mesma rede local que estiverem com o aplicativo aberto, inclusive no de quem clicou.

Cada alerta fica registrado em um log, que pode ser baixado pela própria tela.

## Como usar

1. Baixe o `BotaoAlerta.exe` na página de **Releases** e abra em cada computador. Não precisa instalar.
2. Na primeira vez, o Windows pergunta sobre o firewall. **Permita o acesso em redes privadas**, senão o computador não recebe os alertas.
3. Deixe o aplicativo aberto. Ele pode ficar minimizado; se for fechado, o computador deixa de receber alertas.

Para abrir junto com o Windows, pressione `Win + R`, digite `shell:startup` e coloque um atalho do aplicativo na pasta que abrir.

**Requisitos:** Windows 10 (versão 1903 ou mais nova) ou Windows 11, que já trazem o .NET Framework 4.8.

## Log

Clique em **Baixar log** para salvar uma cópia em CSV, que abre no Excel.

| DataHora | Tipo | Usuario | Computador |
| --- | --- | --- | --- |
| 2026-01-15 14:32:10 | Enviado | maria | RECEPCAO |
| 2026-01-15 15:05:47 | Recebido | joao | ESTOQUE |

- **Enviado**: o botão foi clicado neste computador.
- **Recebido**: o alerta veio de outro computador.

Cada computador mantém o próprio log em `%LocalAppData%\BotaoAlerta\log.csv`. Alertas disparados enquanto o aplicativo estava fechado não aparecem no log daquele computador.

## Como funciona

Não há servidor. O alerta é enviado por broadcast UDP na porta `45800`, então:

- só alcança computadores na mesma rede local (mesma sub-rede);
- algumas redes Wi-Fi, principalmente de visitantes, bloqueiam a comunicação entre dispositivos;
- não há autenticação: use em uma rede confiável;
- não há confirmação de recebimento, então não substitui um sistema de emergência.

## Compilar

Abra o `BotaoAlerta.csproj` no Visual Studio 2022 ou mais novo, ou use o SDK do .NET:

```
dotnet build -c Release
```

O executável fica em `bin/Release/net48/BotaoAlerta.exe`.

A cada push, o GitHub Actions compila o projeto. Para publicar uma versão com o `.exe` em Releases:

```
git tag v1.0.0
git push origin v1.0.0
```

## Estrutura

| Arquivo | Função |
| --- | --- |
| `FormPrincipal.cs` | Tela: botão, status e download do log |
| `RedeAlerta.cs` | Envio e recebimento dos alertas na rede |
| `SomAlerta.cs` | Geração e reprodução da sirene |
| `RegistroLog.cs` | Gravação e exportação do log |
| `Program.cs` | Inicialização e bloqueio de segunda instância |
