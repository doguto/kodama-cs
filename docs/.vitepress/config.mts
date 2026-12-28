import { slugify } from '@mdit-vue/shared'
import { defineConfig } from 'vitepress'

type Page = [path: string, en: string, ja: string]

const tutorial: Page[] = [
  ['first-tree', 'Your first tree', '最初のツリー'],
  ['patrol', 'Patrolling', '見回り'],
  ['chase', 'Chasing the player', '見つけたら追いかける'],
  ['attack', 'Counting ammo', '弾数を数える'],
  ['subtree', 'Splitting the tree', 'ツリーを分ける'],
  ['debug', 'Watching and fixing', '見る・直す'],
  ['spawn', 'Spawning many', 'たくさん出す'],
]

const reference: Page[] = [
  ['execution', 'Execution model', '実行モデル'],
  ['builtin-nodes', 'Built-in nodes', '組み込みノード'],
  ['tree-definition', 'Definition files', '定義ファイル'],
  ['blackboard', 'Ports and Blackboard', 'ポートと Blackboard'],
  ['script', 'Script', 'スクリプト'],
  ['custom-nodes', 'Writing nodes', 'ノードを作る'],
  ['running', 'Running', '実行'],
  ['optimization', 'Optimization', '最適化'],
  ['graph-editor', 'Graph editor', 'グラフエディタ'],
  ['errors', 'Errors', 'エラー'],
  ['api', 'API', 'API'],
]

function createTheme(isJapanese: boolean) {
  const root = isJapanese ? '/ja' : ''
  const toItems = (directory: string, pages: Page[]) =>
    pages.map(([path, en, ja]) => ({ text: isJapanese ? ja : en, link: `${root}/${directory}/${path}` }))
  const tutorialText = isJapanese ? 'チュートリアル' : 'Tutorial'
  const referenceText = isJapanese ? 'リファレンス' : 'Reference'

  return {
    nav: [
      { text: tutorialText, link: `${root}/tutorial/first-tree`, activeMatch: `^${root}/tutorial/` },
      { text: referenceText, link: `${root}/reference/execution`, activeMatch: `^${root}/reference/` },
    ],
    sidebar: [
      { text: tutorialText, items: toItems('tutorial', tutorial) },
      { text: referenceText, items: toItems('reference', reference) },
    ],
  }
}

export default defineConfig({
  title: 'kodama-cs',
  description: 'Behavior tree library for Unity',
  base: '/kodama-cs/',
  cleanUrls: true,
  // 設計はサイトに載せない
  srcExclude: ['design_ja.md'],
  markdown: {
    // 既定では「ド」が「ト」と濁点に分かれ、書いたリンクと一致しない
    anchor: { slugify: text => slugify(text).normalize('NFC') },
  },
  locales: {
    root: { label: 'English', lang: 'en', themeConfig: createTheme(false) },
    ja: {
      label: '日本語',
      lang: 'ja',
      description: 'Unity 向け Behavior Tree ライブラリ',
      themeConfig: {
        ...createTheme(true),
        outline: { label: '目次' },
        docFooter: { prev: '前へ', next: '次へ' },
        darkModeSwitchLabel: '外観',
        sidebarMenuLabel: 'メニュー',
        returnToTopLabel: '上へ戻る',
        langMenuLabel: '言語',
      },
    },
  },
  themeConfig: {
    outline: [2, 3],
    socialLinks: [{ icon: 'github', link: 'https://github.com/doguto/kodama-cs' }],
    search: {
      provider: 'local',
      options: {
        locales: {
          ja: {
            translations: {
              button: { buttonText: '検索', buttonAriaLabel: '検索' },
              modal: {
                displayDetails: '詳細を表示',
                resetButtonTitle: '消去',
                backButtonTitle: '閉じる',
                noResultsText: '見つかりません:',
                footer: { selectText: '開く', navigateText: '移動', closeText: '閉じる' },
              },
            },
          },
        },
        miniSearch: {
          options: {
            // 日本語は空白で区切られないので、単語に分ける
            tokenize: (text: string) =>
              Array.from(new Intl.Segmenter('ja', { granularity: 'word' }).segment(text))
                .filter(segment => segment.isWordLike)
                .map(segment => segment.segment),
          },
        },
      },
    },
  },
})
