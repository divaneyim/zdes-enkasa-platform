/**
 * Enkasa Şube Navigasyon Tip Tanımlamaları
 */
import { PersonelProfili } from './personel';

export type RootStackParamList = {
  StaffLogin: undefined;
  StaffDashboard: { personel?: PersonelProfili } | undefined;
};

declare global {
  namespace ReactNavigation {
    interface RootParamList extends RootStackParamList {}
  }
}
