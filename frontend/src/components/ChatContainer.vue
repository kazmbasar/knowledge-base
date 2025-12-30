<script setup lang="ts">
import { ref, nextTick, watch } from 'vue';
import { chatApi } from '../services/api';
import type { ChatMessage } from '../types';

const messages = ref<ChatMessage[]>([]);
const inputMessage = ref('');
const isLoading = ref(false);
const sessionId = ref<string | null>(null);
const messagesContainer = ref<HTMLElement | null>(null);

const scrollToBottom = () => {
  nextTick(() => {
    if (messagesContainer.value) {
      messagesContainer.value.scrollTop = messagesContainer.value.scrollHeight;
    }
  });
};

watch(messages, scrollToBottom, { deep: true });

const sendMessage = async () => {
  if (!inputMessage.value.trim() || isLoading.value) return;

  const userMessage = inputMessage.value.trim();
  inputMessage.value = '';
  
  // Add user message
  messages.value.push({
    id: Date.now().toString(),
    isUserMessage: true,
    content: userMessage,
    createdAt: new Date().toISOString(),
  });

  isLoading.value = true;

  try {
    const response = await chatApi.sendMessage({
      message: userMessage,
      sessionId: sessionId.value || undefined,
    });

    sessionId.value = response.sessionId;

    // Add AI response
    messages.value.push({
      id: Date.now().toString() + '-ai',
      isUserMessage: false,
      content: response.response,
      createdAt: new Date().toISOString(),
      sources: response.sources,
    });
  } catch (error) {
    messages.value.push({
      id: Date.now().toString() + '-error',
      isUserMessage: false,
      content: 'Bir hata oluştu. Lütfen Ollama servisinin çalıştığından emin olun.',
      createdAt: new Date().toISOString(),
    });
  } finally {
    isLoading.value = false;
  }
};

const clearChat = async () => {
  if (sessionId.value) {
    await chatApi.clearHistory(sessionId.value);
  }
  messages.value = [];
  sessionId.value = null;
};

const formatDate = (dateString: string) => {
  return new Date(dateString).toLocaleTimeString('tr-TR', {
    hour: '2-digit',
    minute: '2-digit',
  });
};
</script>

<template>
  <div class="flex flex-col h-full">
    <!-- Header -->
    <div class="px-6 py-4 border-b border-gray-200 dark:border-dark-100 flex justify-between items-center">
      <div>
        <h2 class="text-xl font-semibold text-gray-900 dark:text-white">Sohbet</h2>
        <p class="text-sm text-gray-500 dark:text-gray-400">Dokümanlarınız hakkında sorular sorun</p>
      </div>
      <button
        v-if="messages.length > 0"
        @click="clearChat"
        class="text-sm text-gray-500 hover:text-red-500 dark:text-gray-400 dark:hover:text-red-400 transition-colors"
      >
        Sohbeti Temizle
      </button>
    </div>

    <!-- Messages -->
    <div
      ref="messagesContainer"
      class="flex-1 overflow-y-auto p-6 space-y-4"
    >
      <!-- Empty State -->
      <div v-if="messages.length === 0" class="h-full flex flex-col items-center justify-center text-center">
        <div class="w-16 h-16 rounded-full bg-primary-100 dark:bg-primary-900/30 flex items-center justify-center mb-4">
          <svg class="w-8 h-8 text-primary-600 dark:text-primary-400" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M8 12h.01M12 12h.01M16 12h.01M21 12c0 4.418-4.03 8-9 8a9.863 9.863 0 01-4.255-.949L3 20l1.395-3.72C3.512 15.042 3 13.574 3 12c0-4.418 4.03-8 9-8s9 3.582 9 8z" />
          </svg>
        </div>
        <h3 class="text-lg font-medium text-gray-900 dark:text-white mb-2">Sohbete Başlayın</h3>
        <p class="text-gray-500 dark:text-gray-400 max-w-sm">
          Yüklediğiniz dokümanlar hakkında sorular sorun. AI asistan size yardımcı olacak.
        </p>
      </div>

      <!-- Message List -->
      <div v-for="message in messages" :key="message.id" class="animate-fade-in-up">
        <!-- User Message -->
        <div v-if="message.isUserMessage" class="flex justify-end">
          <div class="max-w-[80%] bg-primary-600 text-white rounded-2xl rounded-tr-sm px-4 py-3 shadow-lg">
            <p class="whitespace-pre-wrap">{{ message.content }}</p>
            <span class="text-xs text-primary-200 mt-1 block text-right">{{ formatDate(message.createdAt) }}</span>
          </div>
        </div>

        <!-- AI Message -->
        <div v-else class="flex justify-start">
          <div class="max-w-[80%]">
            <div class="bg-white dark:bg-dark-100 rounded-2xl rounded-tl-sm px-4 py-3 shadow-lg border border-gray-100 dark:border-dark-100">
              <p class="text-gray-800 dark:text-gray-200 whitespace-pre-wrap">{{ message.content }}</p>
              <span class="text-xs text-gray-400 mt-1 block">{{ formatDate(message.createdAt) }}</span>
            </div>

            <!-- Sources -->
            <div v-if="message.sources?.length" class="mt-2 space-y-1">
              <p class="text-xs text-gray-500 dark:text-gray-400 font-medium">Kaynaklar:</p>
              <div v-for="source in message.sources" :key="source.documentId" class="flex items-start gap-2 text-xs">
                <svg class="w-3 h-3 text-primary-500 mt-0.5 flex-shrink-0" fill="currentColor" viewBox="0 0 20 20">
                  <path d="M4 4a2 2 0 012-2h4.586A2 2 0 0112 2.586L15.414 6A2 2 0 0116 7.414V16a2 2 0 01-2 2H6a2 2 0 01-2-2V4z" />
                </svg>
                <span class="text-gray-600 dark:text-gray-400">
                  {{ source.fileName }} <span class="text-gray-400">({{ Math.round(source.relevanceScore * 100) }}%)</span>
                </span>
              </div>
            </div>
          </div>
        </div>
      </div>

      <!-- Loading Indicator -->
      <div v-if="isLoading" class="flex justify-start">
        <div class="bg-white dark:bg-dark-100 rounded-2xl rounded-tl-sm px-4 py-3 shadow-lg border border-gray-100 dark:border-dark-100">
          <div class="flex space-x-1">
            <span class="typing-dot"></span>
            <span class="typing-dot"></span>
            <span class="typing-dot"></span>
          </div>
        </div>
      </div>
    </div>

    <!-- Input -->
    <div class="p-4 border-t border-gray-200 dark:border-dark-100">
      <form @submit.prevent="sendMessage" class="flex gap-3">
        <input
          v-model="inputMessage"
          type="text"
          placeholder="Bir soru sorun..."
          class="flex-1 px-4 py-3 rounded-xl border border-gray-200 dark:border-dark-100 bg-white dark:bg-dark-200 text-gray-900 dark:text-white placeholder-gray-400 focus:outline-none focus:ring-2 focus:ring-primary-500 focus:border-transparent transition-all"
          :disabled="isLoading"
        />
        <button
          type="submit"
          :disabled="!inputMessage.trim() || isLoading"
          class="px-6 py-3 bg-primary-600 hover:bg-primary-700 disabled:bg-gray-300 dark:disabled:bg-gray-700 text-white rounded-xl font-medium transition-all disabled:cursor-not-allowed"
        >
          <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 19l9 2-9-18-9 18 9-2zm0 0v-8" />
          </svg>
        </button>
      </form>
    </div>
  </div>
</template>
