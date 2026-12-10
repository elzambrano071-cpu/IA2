FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY PulsoPC.Web/PulsoPC.Web.csproj PulsoPC.Web/
RUN dotnet restore PulsoPC.Web/PulsoPC.Web.csproj
COPY PulsoPC.Web/ PulsoPC.Web/
WORKDIR /src/PulsoPC.Web
RUN dotnet publish PulsoPC.Web.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080}
ENTRYPOINT ["dotnet", "PulsoPC.Web.dll"]
