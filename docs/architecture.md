# Architecture

The standalone business route supplies the provider and renders Workspace around an Expo Router slot. Feature screens have no router imports. The page registry supplies labels, icons and paths. The first five entries form mobile navigation. At 1024 logical pixels the workspace shows a sidebar. Cards wrap independently.

A feature requests overview data through WithOverview. It handles loading, failures and retries. BusinessService returns the Overview model with aggregate totals and selected examples. Examples represent a subset of leads. Ad cost per lead uses campaign spend divided by attributed leads. The summary uses a text template.

Zustand persists the demo plan and language in separate AsyncStorage keys. The user and organization are simulated in memory. No secrets are persisted. Add feature stores only for state shared across screens. Keep localized navigation in the dictionary and expand it for full Tamil content before release.

Theme tokens define primary violet for actions and icons, royal violet for emphasis and pressed states, and pale violet for navigation selection. Status colors retain separate meanings.
