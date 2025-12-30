<script setup lang="ts">
import { ref, onMounted, onUnmounted, computed } from 'vue';
import { documentApi } from '../services/api';
import type { Document } from '../types';

const documents = ref<Document[]>([]);
const isLoading = ref(false);
const isUploading = ref(false);
const uploadProgress = ref(0);
const isDragOver = ref(false);
const fileInput = ref<HTMLInputElement | null>(null);
let pollingInterval: ReturnType<typeof setInterval> | null = null;

// Check if any document is still being processed
const hasProcessingDocuments = computed(() => 
  documents.value.some(doc => !doc.isProcessed)
);

const loadDocuments = async () => {
  isLoading.value = true;
  try {
    const result = await documentApi.getAll();
    documents.value = result.documents;
  } catch (error) {
    console.error('Failed to load documents:', error);
  } finally {
    isLoading.value = false;
  }
};

// Start polling when there are processing documents
const startPolling = () => {
  if (pollingInterval) return;
  pollingInterval = setInterval(async () => {
    if (hasProcessingDocuments.value) {
      const result = await documentApi.getAll();
      documents.value = result.documents;
    } else {
      stopPolling();
    }
  }, 3000); // Check every 3 seconds
};

const stopPolling = () => {
  if (pollingInterval) {
    clearInterval(pollingInterval);
    pollingInterval = null;
  }
};

onMounted(() => {
  loadDocuments();
  startPolling();
});

onUnmounted(stopPolling);

const handleDrop = (e: DragEvent) => {
  isDragOver.value = false;
  const files = e.dataTransfer?.files;
  if (files?.length) {
    uploadFiles(Array.from(files));
  }
};

const handleFileSelect = (e: Event) => {
  const input = e.target as HTMLInputElement;
  if (input.files?.length) {
    uploadFiles(Array.from(input.files));
    input.value = '';
  }
};

const uploadFiles = async (files: File[]) => {
  const allowedTypes = ['.pdf', '.docx', '.txt'];
  
  for (const file of files) {
    const ext = '.' + file.name.split('.').pop()?.toLowerCase();
    if (!allowedTypes.includes(ext)) {
      alert(`${file.name} desteklenmiyor. Desteklenen formatlar: PDF, DOCX, TXT`);
      continue;
    }

    isUploading.value = true;
    uploadProgress.value = 0;

    try {
      const newDoc = await documentApi.upload(file);
      documents.value.unshift(newDoc);
    } catch (error) {
      console.error('Upload failed:', error);
      alert(`${file.name} yüklenemedi.`);
    }
  }

  isUploading.value = false;
  startPolling(); // Start polling to track processing status
};

const deleteDocument = async (id: string) => {
  if (!confirm('Bu dokümanı silmek istediğinize emin misiniz?')) return;

  try {
    await documentApi.delete(id);
    documents.value = documents.value.filter(d => d.id !== id);
  } catch (error) {
    console.error('Delete failed:', error);
  }
};

const formatFileSize = (bytes: number) => {
  if (bytes < 1024) return bytes + ' B';
  if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(1) + ' KB';
  return (bytes / (1024 * 1024)).toFixed(1) + ' MB';
};

const formatDate = (dateString: string) => {
  return new Date(dateString).toLocaleDateString('tr-TR', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
  });
};

const getFileIcon = (type: string) => {
  switch (type.toLowerCase()) {
    case 'pdf': return '📄';
    case 'docx': return '📝';
    case 'txt': return '📃';
    default: return '📁';
  }
};
</script>

<template>
  <div class="p-6 h-full overflow-y-auto">
    <div class="max-w-4xl mx-auto">
      <!-- Header -->
      <div class="mb-6">
        <h2 class="text-2xl font-bold text-gray-900 dark:text-white">Dokümanlar</h2>
        <p class="text-gray-500 dark:text-gray-400">PDF, DOCX veya TXT dosyalarınızı yükleyin</p>
      </div>

      <!-- Upload Area -->
      <div
        @dragover.prevent="isDragOver = true"
        @dragleave.prevent="isDragOver = false"
        @drop.prevent="handleDrop"
        @click="fileInput?.click()"
        :class="[
          'relative border-2 border-dashed rounded-2xl p-8 mb-6 cursor-pointer transition-all',
          isDragOver 
            ? 'border-primary-500 bg-primary-50 dark:bg-primary-900/20' 
            : 'border-gray-200 dark:border-dark-100 hover:border-primary-400 hover:bg-gray-50 dark:hover:bg-dark-200'
        ]"
      >
        <input
          ref="fileInput"
          type="file"
          accept=".pdf,.docx,.txt"
          multiple
          class="hidden"
          @change="handleFileSelect"
        />

        <div class="text-center">
          <div class="w-16 h-16 mx-auto mb-4 rounded-full bg-primary-100 dark:bg-primary-900/30 flex items-center justify-center">
            <svg class="w-8 h-8 text-primary-600 dark:text-primary-400" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M7 16a4 4 0 01-.88-7.903A5 5 0 1115.9 6L16 6a5 5 0 011 9.9M15 13l-3-3m0 0l-3 3m3-3v12" />
            </svg>
          </div>
          <p class="text-lg font-medium text-gray-900 dark:text-white mb-1">
            {{ isDragOver ? 'Bırakın!' : 'Dosyaları sürükleyin veya tıklayın' }}
          </p>
          <p class="text-sm text-gray-500 dark:text-gray-400">
            PDF, DOCX, TXT formatları desteklenir
          </p>
        </div>

        <!-- Upload Progress -->
        <div v-if="isUploading" class="absolute inset-0 bg-white/80 dark:bg-dark-300/80 rounded-2xl flex items-center justify-center">
          <div class="text-center">
            <div class="w-12 h-12 border-4 border-primary-200 border-t-primary-600 rounded-full animate-spin mx-auto mb-3"></div>
            <p class="text-sm text-gray-600 dark:text-gray-400">Yükleniyor...</p>
          </div>
        </div>
      </div>

      <!-- Document List -->
      <div v-if="isLoading" class="text-center py-12">
        <div class="w-10 h-10 border-4 border-primary-200 border-t-primary-600 rounded-full animate-spin mx-auto"></div>
      </div>

      <div v-else-if="documents.length === 0" class="text-center py-12">
        <div class="w-16 h-16 mx-auto mb-4 rounded-full bg-gray-100 dark:bg-dark-200 flex items-center justify-center">
          <svg class="w-8 h-8 text-gray-400" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M9 12h6m-6 4h6m2 5H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z" />
          </svg>
        </div>
        <p class="text-gray-500 dark:text-gray-400">Henüz doküman yüklenmedi</p>
      </div>

      <div v-else class="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
        <div
          v-for="doc in documents"
          :key="doc.id"
          class="group bg-white dark:bg-dark-100 rounded-xl p-4 shadow-sm border border-gray-100 dark:border-dark-100 hover:shadow-md transition-all"
        >
          <div class="flex items-start gap-3">
            <span class="text-3xl">{{ getFileIcon(doc.type) }}</span>
            <div class="flex-1 min-w-0">
              <h3 class="font-medium text-gray-900 dark:text-white truncate" :title="doc.originalFileName">
                {{ doc.originalFileName }}
              </h3>
              <p class="text-sm text-gray-500 dark:text-gray-400">
                {{ formatFileSize(doc.fileSize) }} • {{ formatDate(doc.createdAt) }}
              </p>
              <div class="flex items-center gap-2 mt-2">
                <span
                  :class="[
                    'inline-flex items-center px-2 py-0.5 rounded-full text-xs font-medium',
                    doc.isProcessed 
                      ? 'bg-green-100 text-green-800 dark:bg-green-900/30 dark:text-green-400' 
                      : 'bg-yellow-100 text-yellow-800 dark:bg-yellow-900/30 dark:text-yellow-400'
                  ]"
                >
                  {{ doc.isProcessed ? `✓ ${doc.chunkCount} parça` : '⏳ İşleniyor...' }}
                </span>
              </div>
            </div>
            <button
              @click.stop="deleteDocument(doc.id)"
              class="opacity-0 group-hover:opacity-100 p-1.5 text-gray-400 hover:text-red-500 dark:hover:text-red-400 transition-all"
              title="Sil"
            >
              <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M19 7l-.867 12.142A2 2 0 0116.138 21H7.862a2 2 0 01-1.995-1.858L5 7m5 4v6m4-6v6m1-10V4a1 1 0 00-1-1h-4a1 1 0 00-1 1v3M4 7h16" />
              </svg>
            </button>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
