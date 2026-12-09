import React, { useEffect, useMemo, useState } from 'react';
import {
  ActivityIndicator,
  Platform,
  SafeAreaView,
  ScrollView,
  StatusBar,
  StyleSheet,
  Text,
  TouchableOpacity,
  View,
} from 'react-native';

const API = 'http://127.0.0.1:5199';

const money = new Intl.NumberFormat('ru-RU', {
  style: 'currency',
  currency: 'RUB',
  minimumFractionDigits: 0,
  maximumFractionDigits: 0,
});

const CATEGORY_COLORS = {
  'Еда': '#F59E0B',
  'Транспорт': '#3B82F6',
  'Учёба': '#8B5CF6',
  'Сервисы': '#14B8A6',
};

function formatDate(value) {
  const [year, month, day] = value.split('-');
  return `${day}.${month}.${year}`;
}

export default function App() {
  const [expenses, setExpenses] = useState([]);
  const [summary, setSummary] = useState({ total: 0, byCategory: [] });
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    let alive = true;
    async function load() {
      try {
        const [listRes, summaryRes] = await Promise.all([
          fetch(`${API}/api/expenses`),
          fetch(`${API}/api/expenses/summary`),
        ]);
        const [list, totals] = await Promise.all([listRes.json(), summaryRes.json()]);
        if (alive) {
          setExpenses(list);
          setSummary(totals);
        }
      } catch (e) {
        if (alive) setError(e.message);
      } finally {
        if (alive) setLoading(false);
      }
    }
    load();
    return () => { alive = false; };
  }, []);

  const max = useMemo(
    () => Math.max(1, ...summary.byCategory.map((item) => item.amount)),
    [summary],
  );

  return (
    <SafeAreaView style={styles.safe}>
      <StatusBar barStyle="light-content" />
      <ScrollView contentContainerStyle={styles.scroll} showsVerticalScrollIndicator={false}>
        <View style={styles.header}>
          <View style={styles.headerTop}>
            <View>
              <Text style={styles.hello}>Привет, Сергей</Text>
              <Text style={styles.subtitle}>декабрь 2026</Text>
            </View>
            <View style={styles.avatar}><Text style={styles.avatarText}>СА</Text></View>
          </View>
          <View style={styles.totalCard}>
            <Text style={styles.totalLabel}>Потрачено за месяц</Text>
            <Text style={styles.totalValue}>{money.format(summary.total)}</Text>
            <View style={styles.totalRow}>
              <Text style={styles.totalHint}>{expenses.length} записей</Text>
              <Text style={styles.totalHint}>средняя {money.format(expenses.length ? summary.total / expenses.length : 0)}</Text>
            </View>
          </View>
        </View>

        {loading && <ActivityIndicator style={{ marginTop: 24 }} color="#0F766E" />}
        {!!error && <Text style={styles.error}>API недоступен: {error}</Text>}

        <View style={styles.sectionHead}>
          <Text style={styles.sectionTitle}>По категориям</Text>
          <Text style={styles.sectionLink}>все</Text>
        </View>
        <View style={styles.card}>
          {summary.byCategory.map((item) => (
            <View key={item.category} style={styles.category}>
              <View style={styles.categoryRow}>
                <View style={[styles.categoryDot, { backgroundColor: CATEGORY_COLORS[item.category] || '#94A3B8' }]} />
                <Text style={styles.categoryName}>{item.category}</Text>
                <Text style={styles.categoryAmount}>{money.format(item.amount)}</Text>
              </View>
              <View style={styles.track}>
                <View
                  style={[
                    styles.fill,
                    {
                      width: `${(item.amount / max) * 100}%`,
                      backgroundColor: CATEGORY_COLORS[item.category] || '#94A3B8',
                    },
                  ]}
                />
              </View>
            </View>
          ))}
        </View>

        <View style={styles.sectionHead}>
          <Text style={styles.sectionTitle}>Последние траты</Text>
          <Text style={styles.sectionLink}>все</Text>
        </View>
        <View style={styles.card}>
          {expenses.map((item) => (
            <View key={item.id} style={styles.expense}>
              <View style={[styles.expenseIcon, { backgroundColor: (CATEGORY_COLORS[item.category] || '#94A3B8') + '22' }]}>
                <Text style={[styles.expenseIconText, { color: CATEGORY_COLORS[item.category] || '#475569' }]}>
                  {item.category.slice(0, 1)}
                </Text>
              </View>
              <View style={styles.expenseText}>
                <Text style={styles.expenseTitle}>{item.title}</Text>
                <Text style={styles.expenseMeta}>{item.category} · {formatDate(item.spentAt)}</Text>
              </View>
              <Text style={styles.expenseAmount}>{money.format(item.amount)}</Text>
            </View>
          ))}
        </View>
        <View style={{ height: 84 }} />
      </ScrollView>

      <View style={styles.tabbar}>
        <Text style={[styles.tab, styles.tabActive]}>Обзор</Text>
        <Text style={styles.tab}>Траты</Text>
        <Text style={styles.tab}>Отчёты</Text>
        <Text style={styles.tab}>Профиль</Text>
      </View>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  safe: { flex: 1, backgroundColor: '#EEF2F7' },
  scroll: {
    paddingBottom: 20,
    maxWidth: 480,
    width: '100%',
    alignSelf: 'center',
  },
  header: { backgroundColor: '#0F2740', paddingHorizontal: 20, paddingTop: 14, paddingBottom: 22, borderBottomLeftRadius: 24, borderBottomRightRadius: 24 },
  headerTop: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' },
  hello: { color: '#F8FAFC', fontSize: 20, fontWeight: '700' },
  subtitle: { color: '#7C8BA1', fontSize: 12, marginTop: 2, textTransform: 'uppercase', letterSpacing: 0.6 },
  avatar: { width: 38, height: 38, borderRadius: 19, backgroundColor: '#14B8A6', alignItems: 'center', justifyContent: 'center' },
  avatarText: { color: '#062A26', fontWeight: '800', fontSize: 13 },
  totalCard: { marginTop: 20, backgroundColor: 'rgba(148,163,184,0.10)', borderWidth: 1, borderColor: 'rgba(148,163,184,0.18)', borderRadius: 16, padding: 16 },
  totalLabel: { color: '#94A3B8', fontSize: 12 },
  totalValue: { color: '#FFFFFF', fontSize: 34, fontWeight: '800', marginTop: 4, fontVariant: ['tabular-nums'] },
  totalRow: { flexDirection: 'row', justifyContent: 'space-between', marginTop: 6 },
  totalHint: { color: '#94A3B8', fontSize: 11 },
  sectionHead: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', paddingHorizontal: 20, marginTop: 20, marginBottom: 10 },
  sectionTitle: { color: '#0F2740', fontSize: 16, fontWeight: '700' },
  sectionLink: { color: '#0F766E', fontSize: 12, fontWeight: '600' },
  card: { backgroundColor: '#FFFFFF', marginHorizontal: 16, borderRadius: 16, padding: 14, borderWidth: 1, borderColor: '#E2E8F0' },
  category: { marginBottom: 12 },
  categoryRow: { flexDirection: 'row', alignItems: 'center', marginBottom: 6 },
  categoryDot: { width: 8, height: 8, borderRadius: 4, marginRight: 8 },
  categoryName: { color: '#334155', fontSize: 13, flex: 1 },
  categoryAmount: { color: '#0F2740', fontSize: 13, fontWeight: '700', fontVariant: ['tabular-nums'] },
  track: { height: 6, backgroundColor: '#EEF2F7', borderRadius: 99, overflow: 'hidden' },
  fill: { height: 6, borderRadius: 99 },
  expense: { flexDirection: 'row', alignItems: 'center', paddingVertical: 10, borderBottomWidth: 1, borderBottomColor: '#F1F5F9' },
  expenseIcon: { width: 36, height: 36, borderRadius: 10, alignItems: 'center', justifyContent: 'center', marginRight: 10 },
  expenseIconText: { fontWeight: '800', fontSize: 14 },
  expenseText: { flex: 1 },
  expenseTitle: { color: '#0F2740', fontSize: 13, fontWeight: '600' },
  expenseMeta: { color: '#94A3B8', fontSize: 11, marginTop: 2 },
  expenseAmount: { color: '#0F2740', fontSize: 13, fontWeight: '700', fontVariant: ['tabular-nums'] },
  error: { color: '#991B1B', marginHorizontal: 20, marginTop: 14, fontSize: 12 },
  tabbar: { position: 'absolute', left: 0, right: 0, bottom: 0, flexDirection: 'row', justifyContent: 'space-around', backgroundColor: '#FFFFFF', paddingTop: 12, paddingBottom: Platform.OS === 'ios' ? 24 : 14, borderTopWidth: 1, borderTopColor: '#E2E8F0' },
  tab: { color: '#94A3B8', fontSize: 11, fontWeight: '600' },
  tabActive: { color: '#0F766E' },
});
