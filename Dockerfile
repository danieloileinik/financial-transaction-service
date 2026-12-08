FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /app

COPY global.json .
COPY src/FinancialTransactionService.Domain/FinancialTransactionService.Domain.csproj src/FinancialTransactionService.Domain/
COPY src/FinancialTransactionService.Application/FinancialTransactionService.Application.csproj src/FinancialTransactionService.Application/
COPY src/FinancialTransactionService.Infrastructure/FinancialTransactionService.Infrastructure.csproj src/FinancialTransactionService.Infrastructure/
COPY src/FinancialTransactionService.Presentation/FinancialTransactionService.Presentation.csproj src/FinancialTransactionService.Presentation/

RUN dotnet restore src/FinancialTransactionService.Presentation/FinancialTransactionService.Presentation.csproj
RUN dotnet tool install dotnet-ef --tool-path /ef-tools --version 10.0.4

COPY src/ ./src/
RUN dotnet publish src/FinancialTransactionService.Presentation/FinancialTransactionService.Presentation.csproj \
    -c Release --no-restore -o /app/publish
RUN /ef-tools/dotnet-ef migrations bundle \
    --project src/FinancialTransactionService.Infrastructure \
    --startup-project src/FinancialTransactionService.Presentation \
    --configuration Release --no-build --output /app/publish/efbundle

FROM mcr.microsoft.com/dotnet/aspnet:10.0
RUN apt-get update \
    && apt-get install -y --no-install-recommends libgssapi-krb5-2 curl \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080
USER $APP_UID
HEALTHCHECK --interval=10s --timeout=3s --start-period=10s CMD ["curl", "--fail", "--silent", "http://127.0.0.1:8080/health"]

ENTRYPOINT ["dotnet", "FinancialTransactionService.Presentation.dll"]
