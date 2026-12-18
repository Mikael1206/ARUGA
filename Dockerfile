FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY PupCms.Web/PupCms.Web.csproj PupCms.Web/
RUN dotnet restore PupCms.Web/PupCms.Web.csproj

COPY PupCms.Web/ PupCms.Web/
RUN dotnet publish PupCms.Web/PupCms.Web.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .


ENV ASPNETCORE_URLS=http://+:${PORT:-8080}
EXPOSE 8080

ENTRYPOINT ["dotnet", "PupCms.Web.dll"]