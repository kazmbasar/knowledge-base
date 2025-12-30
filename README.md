# AI-Powered Enterprise Knowledge Base

Kurumsal AI destekli bilgi bankası uygulaması. Şirket çalışanları dahili dokümanları yükleyebilir ve RAG (Retrieval-Augmented Generation) tabanlı sohbet arayüzü ile bilgi alabilir.

## 🚀 Özellikler

- **Doküman Yükleme**: PDF, DOCX, TXT formatlarını destekler
- **RAG Tabanlı Sohbet**: Yüklenen dokümanlar üzerinden akıllı arama
- **Kaynak Referansları**: Cevaplarda kullanılan doküman kaynakları
- **Hibrit AI**: Groq API (chat) + Ollama (embeddings)
- **Modern UI**: Vue 3 + Tailwind CSS ile karanlık/aydınlık tema

## 🏗️ Mimari

```
┌─────────────────┐     ┌─────────────────┐     ┌─────────────────┐
│   Vue 3 + TS    │────▶│   .NET 8 API    │────▶│   SQLite DB     │
│   (Frontend)    │     │ Clean Arch.     │     │ (Vector Store)  │
└─────────────────┘     └────────┬────────┘     └─────────────────┘
                                 │
                    ┌────────────┴────────────┐
                    ▼                         ▼
            ┌───────────────┐         ┌───────────────┐
            │   Groq API    │         │    Ollama     │
            │ (LLM - Chat)  │         │ (Embeddings)  │
            └───────────────┘         └───────────────┘
```

## 📋 Gereksinimler

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- [Node.js 18+](https://nodejs.org/)
- [Ollama](https://ollama.ai/) (sadece embedding için)
- [Groq API Key](https://console.groq.com/keys)

## 🛠️ Kurulum

### 1. Ollama Kurulumu (Embedding için)

```bash
# Ollama'yı indirin ve kurun: https://ollama.ai

# Sadece embedding modelini indirin
ollama pull nomic-embed-text

# Ollama'yı başlatın
ollama serve
```

### 2. Groq API Key

1. [console.groq.com](https://console.groq.com/keys) adresinden ücretsiz API key alın
2. `backend/src/KnowledgeBase.API/appsettings.json` dosyasına ekleyin:

```json
{
  "Groq": {
    "ApiKey": "YOUR_GROQ_API_KEY",
    "Model": "llama-3.3-70b-versatile"
  }
}
```

### 3. Backend Kurulumu

```bash
cd backend

# Bağımlılıkları geri yükle
dotnet restore

# Çalıştır
dotnet run --project src/KnowledgeBase.API
```

Backend başlatıldığında:
- API: `http://localhost:5000`
- Swagger: `http://localhost:5000/swagger`

### 4. Frontend Kurulumu

```bash
cd frontend

# Bağımlılıkları yükle
npm install

# Geliştirme sunucusunu başlat
npm run dev
```

Frontend başlatıldığında: `http://localhost:5173`

## 📁 Proje Yapısı

```
knowledge-base/
├── backend/                      # .NET 8 Clean Architecture
│   ├── src/
│   │   ├── KnowledgeBase.API/           # REST API Controllers
│   │   ├── KnowledgeBase.Application/   # DTOs, Interfaces
│   │   ├── KnowledgeBase.Domain/        # Entities, Enums
│   │   └── KnowledgeBase.Infrastructure/ # Services, AI, Persistence
│   └── KnowledgeBase.sln
│
├── frontend/                     # Vue 3 + TypeScript + Tailwind
│   ├── src/
│   │   ├── components/           # Vue bileşenleri
│   │   ├── services/             # API istemcisi
│   │   └── types/                # TypeScript tipleri
│   └── package.json
│
└── sample-docs/                  # Örnek test dokümanları
```

## 🔧 Konfigürasyon

### Backend (`appsettings.json`)

```json
{
  "Ollama": {
    "BaseUrl": "http://localhost:11434",
    "EmbeddingModel": "nomic-embed-text"
  },
  "Groq": {
    "ApiKey": "YOUR_API_KEY",
    "Model": "llama-3.3-70b-versatile"
  },
  "VectorStore": {
    "ConnectionString": "Data Source=knowledge_base.db"
  }
}
```

### Ortam Değişkenleri (Alternatif)

```bash
# Windows
set Groq__ApiKey=YOUR_API_KEY

# Linux/Mac
export Groq__ApiKey=YOUR_API_KEY
```

## 📝 API Endpointleri

| Method | Endpoint | Açıklama |
|--------|----------|----------|
| POST | `/api/documents/upload` | Doküman yükle |
| GET | `/api/documents` | Tüm dokümanları listele |
| GET | `/api/documents/{id}` | Tek doküman detayı |
| DELETE | `/api/documents/{id}` | Doküman sil |
| POST | `/api/chat` | Sohbet mesajı gönder |
| GET | `/api/chat/history/{sessionId}` | Sohbet geçmişi |
| DELETE | `/api/chat/history/{sessionId}` | Geçmişi temizle |

## 🎯 Kullanım

1. **Ollama'yı başlatın**: `ollama serve`
2. **Backend'i çalıştırın**: `cd backend && dotnet run --project src/KnowledgeBase.API`
3. **Frontend'i çalıştırın**: `cd frontend && npm run dev`
4. **Doküman yükleyin**: "Dokümanlar" sekmesinden PDF/DOCX/TXT dosyaları yükleyin
5. **Sohbet edin**: "Sohbet" sekmesinden dokümanlarınız hakkında sorular sorun

## 🧪 Örnek Sorular

Örnek dokümanlar yüklendikten sonra:
- "Yıllık izin hakkım kaç gün?"
- "Uzaktan çalışma kuralları nelerdir?"
- "Sprint toplantıları ne zaman yapılır?"
- "ABC CRM 360'ın fiyatı nedir?"

## 🔒 Güvenlik Notları

- API key'leri `.gitignore` ile git'e eklenmez
- `appsettings.Development.json` dosyasını lokal geliştirme için kullanın
- Production'da environment variables kullanın

## 📄 Lisans

MIT License
