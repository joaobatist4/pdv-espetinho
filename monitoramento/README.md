# Monitoramento — PDV Espetim do Bigode

Stack de observabilidade da aplicação: **Grafana** (dashboards), **Prometheus** (métricas) e
**Jaeger** (tracing distribuído). Roda em containers separados da aplicação, mas na mesma
rede Docker (`pdv-network`), para que a API consiga exportar métricas/traces para cá.

## Como subir

A rede `pdv-network` é compartilhada com o `docker-compose.yml` da raiz do projeto — só
precisa ser criada uma vez, não importa qual dos dois compose sobe primeiro:

```bash
docker network create pdv-network   # só na primeira vez, em qualquer ordem
cd monitoramento
docker compose up -d
```

Se a aplicação (`docker-compose.yml` da raiz) ainda não estiver no ar, a stack de
monitoramento sobe normalmente — o Prometheus só vai marcar o alvo `pdv-espetinho-api`
como indisponível até a API subir, e a API só loga uma falha ao tentar exportar traces
enquanto o Jaeger não estiver acessível. Nenhum dos dois lados trava o outro.

## Acessos

| Serviço | URL | Observação |
|---|---|---|
| Grafana | http://localhost:3000 | login `admin` / senha em `GRAFANA_ADMIN_PASSWORD` (default `admin`, troque no `.env`) |
| Prometheus | http://localhost:9090 | `/targets` mostra se a API está sendo raspada com sucesso |
| Jaeger UI | http://localhost:16686 | busca de traces por serviço/operação |

Dashboard **"PDV Espetinho — API"** já vem provisionado no Grafana (pasta raiz), com
requisições por rota, erros 5xx, latência p95, requisições em andamento, memória do
processo e heap do GC. Os datasources Prometheus e Jaeger também já vêm configurados
automaticamente — nada para clicar manualmente.

## Como a API se conecta aqui

- **Métricas**: a API expõe `GET /metrics` (formato Prometheus, via
  `OpenTelemetry.Exporter.Prometheus.AspNetCore`). O Prometheus deste compose faz scrape
  em `api:8080/metrics` a cada 15s (`prometheus/prometheus.yml`).
- **Traces**: a API exporta via OTLP/gRPC para `Otel:Endpoint` (config em
  `backend/src/PdvEspetinho.Api/appsettings.json`). No `docker-compose.yml` da raiz esse
  endpoint é `http://jaeger:4317`; rodando a API localmente com `dotnet run`
  (`appsettings.Development.json`), é `http://localhost:4317` — funciona porque este
  compose publica a porta 4317 no host.

**Importante sobre nomes de métrica**: o Prometheus 3.x negocia nomes UTF-8 (com ponto,
ex. `http.server.request.duration_seconds_count`) por padrão com exporters OpenTelemetry.
O scrape config força `metric_name_escaping_scheme: underscores` para manter o padrão
clássico do PromQL (`http_server_request_duration_seconds_count`) — se algum dia trocar
para outro coletor de métricas, vale revisitar essa config.

## Variáveis de ambiente (opcional)

Crie um `.env` dentro de `monitoramento/` se quiser trocar a senha padrão do Grafana:

```
GRAFANA_ADMIN_PASSWORD=uma-senha-forte
```
