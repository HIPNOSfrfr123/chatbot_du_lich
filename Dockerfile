# Bản web: docker build -t dulich . && docker run -p 8080:8080 -e PORT=8080 -e LLM_API_KEY=... dulich
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY prompts prompts
COPY backend backend
RUN dotnet publish backend/DuLichChatbot/DuLichChatbot.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
COPY 02_Data_DuLich/du_lich.db DATA_LICENSE.md ./
RUN mkdir -p data && chown -R $APP_UID /app
ENV DB_PATH=du_lich.db \
    PORT=8080 \
    DOTNET_gcServer=0 \
    DOTNET_GCConserveMemory=5 \
    LLM_BASE_URL=https://generativelanguage.googleapis.com/v1beta/openai \
    LLM_MODEL=gemini-3.1-flash-lite \
    LLM_FALLBACK_MODELS=gemini-3.5-flash-lite \
    LLM_TEMPERATURE=0.4 \
    LLM_TIMEOUT_SECONDS=60
USER $APP_UID
ENTRYPOINT ["dotnet", "DuLichChatbot.dll"]
