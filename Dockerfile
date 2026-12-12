# syntax=docker/dockerfile:1

# Build: restore first (cached until a project file changes), then publish.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json nuget.config .editorconfig Directory.Build.props Directory.Packages.props ./
COPY src/MvcBlog.Web/MvcBlog.Web.csproj src/MvcBlog.Web/
RUN dotnet restore src/MvcBlog.Web/MvcBlog.Web.csproj
COPY src/ src/
RUN dotnet publish src/MvcBlog.Web/MvcBlog.Web.csproj --configuration Release --no-restore --output /app /p:UseAppHost=false

# Runtime: ASP.NET Core only, running as the image's non-root "app" user.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .
# The LocalDisk storage provider writes here; everything else stays read-only for the app user.
RUN mkdir -p /app/App_Data/uploads && chown -R "$APP_UID" /app/App_Data
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "MvcBlog.Web.dll"]
