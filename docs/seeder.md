# Script de Carga de Dados (`MicroMob.Seeder`)

O projeto [MicroMob.Seeder](../scripts/MicroMob.Seeder/MicroMob.Seeder.csproj) gera dados fictícios em massa (usando Bogus) diretamente no banco SQLite da API para testes de desempenho e demonstrações.

## Pré-requisito

Execute a `MicroMob.API` pelo menos uma vez antes de rodar o script, para garantir que o arquivo `MicroMob.API/micromob.db` e o usuário `root` já tenham sido criados.

## Comandos principais

Execute a partir da raiz do repositório:

### 1. Carga padrão (80.000 clientes)

```powershell
dotnet run -c Release --project scripts/MicroMob.Seeder -- --clear
```

### 2. Carga reduzida para demonstração rápida

```powershell
dotnet run -c Release --project scripts/MicroMob.Seeder -- --clear --customers 5000 --operators 20 --stations 40 --spaces-per-station 10 --vehicles 300
```

### 3. Apenas limpar o banco (preservando o usuário `root`)

```powershell
dotnet run -c Release --project scripts/MicroMob.Seeder -- --clear --customers 0 --operators 0 --stations 0 --spaces-per-station 0 --vehicles 0
```

## Parâmetros disponíveis

| Parâmetro | Padrão | Descrição |
| --- | --- | --- |
| `--clear` | `false` | Remove os registros existentes antes de popular, preservando o usuário `root`. |
| `--customers <n>` | `80000` | Quantidade de clientes a gerar. |
| `--operators <n>` | `50` | Quantidade de operadores a gerar. |
| `--stations <n>` | `120` | Quantidade de estações a gerar. |
| `--spaces-per-station <n>` | `20` | Quantidade de vagas criadas por estação. |
| `--vehicles <n>` | `3000` | Quantidade de veículos a gerar (cerca de 60% das vagas ativas são ocupadas automaticamente). |
| `--password <texto>` | `Teste@123` | Senha padrão aplicada aos usuários gerados. |
| `--db <caminho>` | `MicroMob.API/micromob.db` | Caminho alternativo para o arquivo SQLite. |

## Acesso com usuários gerados

Os e-mails gerados seguem o formato `operador.<tag>.<n>@micromob-seed.test` e `cliente.<tag>.<n>@micromob-seed.test`, todos utilizando a senha definida em `--password` (`Teste@123` por padrão).
