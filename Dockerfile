FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY FinancialWords.Core/FinancialWords.Core.csproj FinancialWords.Core/
COPY FinancialWords.Web/FinancialWords.Web.csproj FinancialWords.Web/
RUN dotnet restore FinancialWords.Web/FinancialWords.Web.csproj
COPY FinancialWords.Core/ FinancialWords.Core/
COPY FinancialWords.Web/ FinancialWords.Web/
RUN dotnet publish FinancialWords.Web/FinancialWords.Web.csproj -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=10000
EXPOSE 10000
USER app
ENTRYPOINT ["dotnet", "FinancialWords.Web.dll"]
