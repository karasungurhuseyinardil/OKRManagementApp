/**
 * What the app says, in each language it speaks.
 *
 * Keys are grouped by where they are read - nav, topBar, a page - and looked
 * up with dots: t('nav.myOkrs'). A key missing from a language falls back to
 * English; a key missing from both shows itself, which is loud enough to
 * notice without breaking the screen.
 *
 * Placeholders are named: 'Delete "{title}"?' with { title }.
 */

export const LANGUAGES = [
    { code: 'tr', label: 'Türkçe', short: 'TR' },
    { code: 'en', label: 'English', short: 'EN' }
];

export const DEFAULT_LANGUAGE = 'en';

export const translations = {
    en: {
        common: {
            save: 'Save',
            saving: 'Saving...',
            cancel: 'Cancel',
            delete: 'Delete',
            edit: 'Edit',
            close: 'Close',
            refresh: 'Refresh',
            dismiss: 'Dismiss',
            confirm: 'Confirm',
            loading: 'Loading...',
            tryAgain: 'Try Again',
            weight: 'Weight',
            title: 'Title',
            status: 'Status',
            progress: 'Progress',
            targetDate: 'Target Date',
            create: 'Create',
            creating: 'Creating...',
            none: 'None'
        },
        language: {
            label: 'Language',
            change: 'Change language'
        },
        nav: {
            dashboard: 'Dashboard',
            companyOkrs: 'Company OKRs',
            teamOkrs: 'Team OKRs',
            organizationTree: 'Organization Tree',
            reports: 'Reports',
            myOkrs: 'My OKRs',
            pendingOkrs: 'Pending OKRs',
            profile: 'Profile',
            adminPanel: 'Admin Panel',
            logout: 'Logout'
        },
        topBar: {
            period: 'Period',
            current: 'current',
            closed: 'closed',
            notifications: 'Notifications',
            notificationsWithUnread: 'Notifications, {count} unread',
            markAllRead: 'Mark all read',
            nothingHere: 'Nothing here yet.'
        }
    },
    tr: {
        common: {
            save: 'Kaydet',
            saving: 'Kaydediliyor...',
            cancel: 'Vazgeç',
            delete: 'Sil',
            edit: 'Düzenle',
            close: 'Kapat',
            refresh: 'Yenile',
            dismiss: 'Kapat',
            confirm: 'Onayla',
            loading: 'Yükleniyor...',
            tryAgain: 'Tekrar Dene',
            weight: 'Ağırlık',
            title: 'Başlık',
            status: 'Durum',
            progress: 'İlerleme',
            targetDate: 'Hedef Tarih',
            create: 'Oluştur',
            creating: 'Oluşturuluyor...',
            none: 'Yok'
        },
        language: {
            label: 'Dil',
            change: 'Dili değiştir'
        },
        nav: {
            dashboard: 'Panel',
            companyOkrs: 'Şirket OKR’ları',
            teamOkrs: 'Takım OKR’ları',
            organizationTree: 'Organizasyon Şeması',
            reports: 'Raporlar',
            myOkrs: 'OKR’larım',
            pendingOkrs: 'Bekleyen OKR’lar',
            profile: 'Profil',
            adminPanel: 'Yönetim Paneli',
            logout: 'Çıkış'
        },
        topBar: {
            period: 'Dönem',
            current: 'güncel',
            closed: 'kapalı',
            notifications: 'Bildirimler',
            notificationsWithUnread: 'Bildirimler, {count} okunmamış',
            markAllRead: 'Tümünü okundu işaretle',
            nothingHere: 'Burada henüz bir şey yok.'
        }
    }
};
