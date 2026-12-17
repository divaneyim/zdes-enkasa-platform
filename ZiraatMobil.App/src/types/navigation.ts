/**
 * React Navigation Tip Tanımlamaları
 */
import { NavigatorScreenParams } from '@react-navigation/native';
import { DekontDetayi } from './banka';

export type MainTabParamList = {
  HomeTab: undefined;
  FastTab: undefined;
  CardsTab: undefined;
  MenuTab: undefined;
};

export type RootStackParamList = {
  Login: undefined;
  Main: NavigatorScreenParams<MainTabParamList>;
  FastTransfer: { defaultIban?: string; defaultAmount?: number } | undefined;
  Cards: undefined;
  Receipt: { receipt: DekontDetayi };
};

declare global {
  namespace ReactNavigation {
    interface RootParamList extends RootStackParamList {}
  }
}
